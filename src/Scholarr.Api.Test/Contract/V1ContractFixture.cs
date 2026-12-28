using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Books;
using Scholarr.Common.ApiNames;
using Scholarr.Common.Serializer;
using Scholarr.Core.Annotations;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Notifications.Webhook;
using Scholarr.Core.ThingiProvider;
using Scholarr.Http;
using Scholarr.Http.REST;
using Scholarr.SignalR;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Contract
{
    // /api/v1 keeps Readarr's names for good (#54), because other programs use it. What it accepts
    // and sends is recorded in v1-api.txt. If a change there is meant, such as a new field, run this
    // test with UPDATE_V1_CONTRACT=1 and commit the file. A renamed or removed line breaks others.
    [TestFixture]
    public class V1ContractFixture : TestBase
    {
        private const string FileName = "v1-api.txt";

        [Test]
        public void v1_should_accept_and_send_what_it_always_did()
        {
            var file = Path.Combine(FindSource(), "Scholarr.Api.Test", "Contract", FileName);
            var actual = Contract().ToList();

            if (Environment.GetEnvironmentVariable("UPDATE_V1_CONTRACT") == "1")
            {
                File.WriteAllText(file, string.Join("\n", actual) + "\n");
            }

            var recorded = File.ReadAllText(file).Replace("\r", string.Empty).TrimEnd('\n').Split('\n');

            // Each line with the heading it is under, because classes share field names
            var before = WithHeadings(recorded).ToHashSet();
            var after = WithHeadings(actual).ToHashSet();
            var gone = before.Except(after).Take(20).ToList();
            var added = after.Except(before).Take(20).ToList();

            gone.Should().BeEmpty("other programs use these; new lines: {0}", string.Join("; ", added));
            added.Should().BeEmpty("new lines must be recorded in {0}", FileName);
        }

        [Test]
        public void the_record_should_match_real_json()
        {
            foreach (var resource in new object[] { new BookResource { Id = 1, Title = "A" }, new AuthorResource { Id = 1, AuthorName = "B" }, new PagingResource<BookResource>() })
            {
                using var json = JsonDocument.Parse(STJson.ToJson(resource));
                var names = json.RootElement.EnumerateObject().Select(p => p.Name).ToList();

                names.Should().NotBeEmpty();
                JsonShapes.Properties(resource.GetType()).Select(p => p.Name).Should().Contain(names);
            }
        }

        private static IEnumerable<string> WithHeadings(IEnumerable<string> lines)
        {
            var heading = string.Empty;

            foreach (var line in lines.Where(l => l.Length > 0))
            {
                if (!line.StartsWith(' '))
                {
                    heading = line;
                }

                yield return line.StartsWith(' ') ? heading + line : line;
            }
        }

        private static IEnumerable<string> Contract()
        {
            var shapes = new JsonShapes();
            var sections = new (string Title, IEnumerable<string> Lines)[]
            {
                ("ROUTES", Routes(shapes)),
                ("MORE QUERY PARAMETERS: read by hand", HandReadParameters()),
                ("COMMANDS: name and fields for POST /api/v1/command", Commands(shapes)),
                ("PROVIDERS: implementation, settings and their fields", Providers()),
                ("UPDATE MESSAGES: names sent to open web pages", Messages()),
                ("SORT KEYS: for sortKey, alone or after a table's name", SortKeys().OrderBy(k => k.Split('.')[0], StringComparer.Ordinal).ThenBy(k => k.Split('.')[1], StringComparer.Ordinal)),
                ("WEBHOOKS", Webhooks(shapes))
            };

            foreach (var (title, lines) in sections)
            {
                yield return "== " + title;

                foreach (var line in lines)
                {
                    yield return line;
                }

                yield return string.Empty;
            }

            yield return "== CLASSES: named after the first place they are used";

            foreach (var line in shapes.Classes())
            {
                yield return line;
            }
        }

        private static IEnumerable<string> Routes(JsonShapes shapes)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddControllers()
                .AddApplicationPart(typeof(BookController).Assembly)
                .AddApplicationPart(typeof(RestResource).Assembly);

            using var provider = services.BuildServiceProvider();

            var actions = provider.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
                .OfType<ControllerActionDescriptor>()
                .Where(a => a.ControllerTypeInfo.Assembly == typeof(BookController).Assembly || a.ControllerTypeInfo.Assembly == typeof(RestResource).Assembly)
                .Select(a => (Action: a, Methods: a.ActionConstraints?.OfType<HttpMethodActionConstraint>().SelectMany(c => c.HttpMethods) ?? Array.Empty<string>()))
                .Select(a => (a.Action, Name: $"{string.Join(",", a.Methods)} /{a.Action.AttributeRouteInfo?.Template}"))
                .OrderBy(a => a.Name.Split(' ')[1].ToLowerInvariant(), StringComparer.Ordinal)
                .ThenBy(a => a.Name, StringComparer.Ordinal);

            foreach (var (action, name) in actions)
            {
                // Routes don't look at upper and lower case
                var heading = name.Split(' ')[0] + " " + name.Split(' ')[1].ToLowerInvariant();

                yield return heading;

                foreach (var parameter in action.Parameters.Cast<ControllerParameterDescriptor>().OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    var source = parameter.BindingInfo?.BindingSource;

                    if (source == BindingSource.Body)
                    {
                        yield return $"  body: {shapes.Describe(parameter.ParameterType, heading + " body")}";
                    }
                    else if (shapes.Describe(parameter.ParameterType, heading + " query").StartsWith('<'))
                    {
                        foreach (var (field, type) in JsonShapes.Properties(parameter.ParameterType))
                        {
                            yield return $"  query {field}: {shapes.Describe(type, heading + " query." + field)}";
                        }
                    }
                    else
                    {
                        var fallback = parameter.ParameterInfo.HasDefaultValue ? $" = {parameter.ParameterInfo.DefaultValue ?? "none"}" : string.Empty;

                        yield return $"  {(source == BindingSource.Path ? "path" : "query")} {parameter.Name}: {shapes.Describe(parameter.ParameterType, heading + " " + parameter.Name)}{fallback}";
                    }
                }

                if (action.MethodInfo.ReturnType != typeof(void))
                {
                    yield return $"  sends: {shapes.Describe(action.MethodInfo.ReturnType, heading)}";
                }
            }
        }

        private static IEnumerable<string> HandReadParameters()
        {
            var read = new Regex("Request\\.(?:Query\\[|Get\\w+QueryParameter\\()\"(\\w+)\"");

            return Directory.GetFiles(Path.Combine(FindSource(), "Scholarr.Api.V1"), "*Controller.cs", SearchOption.AllDirectories)
                .SelectMany(f => read.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
                .Distinct()
                .OrderBy(n => n, StringComparer.Ordinal);
        }

        private static IEnumerable<string> Commands(JsonShapes shapes)
        {
            var common = JsonShapes.Properties(typeof(Command)).Select(p => p.Name).ToHashSet();

            foreach (var (name, type) in Implementations(typeof(Command)).Select(t => (NameTranslator.ToV1.Command(t.Name.Replace("Command", string.Empty)), t)).OrderBy(c => c.Item1 + "Command", StringComparer.Ordinal))
            {
                yield return name;

                foreach (var (field, fieldType) in JsonShapes.Properties(type).Where(p => !common.Contains(p.Name)))
                {
                    yield return $"  {field}: {shapes.Describe(fieldType, name + "." + field)}";
                }
            }
        }

        private static IEnumerable<string> Providers()
        {
            foreach (var type in Implementations(typeof(IProvider)))
            {
                var settings = type.GetInterfaces().Append(type.BaseType).Append(type.BaseType?.BaseType)
                    .Where(t => t is { IsGenericType: true })
                    .SelectMany(t => t.GetGenericArguments())
                    .FirstOrDefault(t => typeof(IProviderConfig).IsAssignableFrom(t));

                yield return $"{type.Name} {settings?.Name}";

                foreach (var field in Fields(settings, string.Empty))
                {
                    yield return "  " + field;
                }
            }
        }

        private static IEnumerable<string> Fields(Type type, string prefix)
        {
            return (type?.GetProperties() ?? Array.Empty<PropertyInfo>())
                .Where(p => p.GetCustomAttribute<FieldDefinitionAttribute>(false) != null)
                .SelectMany(p => p.PropertyType.Namespace != null && p.PropertyType.IsClass && p.PropertyType.Namespace.StartsWith("Scholarr")
                    ? Fields(p.PropertyType, prefix + JsonNamingPolicy.CamelCase.ConvertName(p.Name) + ".")
                    : new[] { prefix + JsonNamingPolicy.CamelCase.ConvertName(p.Name) })
                .OrderBy(n => n, StringComparer.Ordinal);
        }

        private static IEnumerable<string> Messages()
        {
            return typeof(BookController).Assembly.GetTypes()
                .Where(t => !t.IsAbstract)
                .Where(t => Bases(t).Any(b => b.IsGenericType && b.GetGenericTypeDefinition() == typeof(RestControllerWithSignalR<,>)))
                .Select(MessageName)
                .Distinct()
                .OrderBy(n => n, StringComparer.Ordinal);
        }

        // The controller works its message name out from its routes when it is created
        private static string MessageName(Type controller)
        {
            var arguments = controller.GetConstructors().Single().GetParameters()
                .Select(p => p.ParameterType == typeof(IBroadcastSignalRMessage) ? new Mock<IBroadcastSignalRMessage>().Object : Fake(p.ParameterType))
                .ToArray();
            var instance = Activator.CreateInstance(controller, arguments);

            return (string)controller.GetProperty("Resource", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(instance);
        }

        private static object Fake(Type type)
        {
            if (type.IsInterface)
            {
                var mock = (Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type));
                mock.DefaultValue = DefaultValue.Mock;
                return mock.Object;
            }

            var constructor = type.GetConstructors().OrderBy(c => c.GetParameters().Length).FirstOrDefault();

            return constructor?.Invoke(constructor.GetParameters().Select(p => Fake(p.ParameterType)).ToArray());
        }

        private static IEnumerable<string> SortKeys()
        {
            // Maps the tables
            RuntimeHelpers.RunClassConstructor(typeof(DbFactory).TypeHandle);

            var mapper = TableMapping.Mapper;

            foreach (var (type, table) in mapper.TableMap)
            {
                var ignored = mapper.ExcludeProperties(type).Select(p => p.Name).ToHashSet();

                foreach (var column in type.GetProperties().Select(p => p.Name).Where(p => !ignored.Contains(p)))
                {
                    // A collection's WorkCount is Readarr's own name; a researcher's was BookCount
                    var key = NameTranslator.ToV1.SortKey(table + ".") + (column == "WorkCount" ? column : NameTranslator.ToV1.SortKey(column));

                    if (mapper.IsValidSortKey(key))
                    {
                        yield return key;
                    }
                }
            }
        }

        private static IEnumerable<string> Webhooks(JsonShapes shapes)
        {
            foreach (var type in Implementations(typeof(WebhookPayload)))
            {
                var name = type.Name.Replace("Webhook", string.Empty).Replace("Payload", string.Empty);

                if (name.Length > 0)
                {
                    yield return $"{name}: {shapes.Describe(type, "webhook " + name)}";
                }
            }
        }

        private static IEnumerable<Type> Implementations(Type of)
        {
            return typeof(Command).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition && of.IsAssignableFrom(t))
                .OrderBy(t => t.Name, StringComparer.Ordinal);
        }

        private static IEnumerable<Type> Bases(Type type)
        {
            for (var b = type.BaseType; b != null; b = b.BaseType)
            {
                yield return b;
            }
        }

        public static string FindSource()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "Scholarr.Api.Test")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("Source tree not found next to the test binaries");
            }

            return Path.Combine(dir.FullName, "src");
        }
    }
}
