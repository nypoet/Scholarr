using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Http;
using Scholarr.Http.REST;
using Scholarr.SignalR;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Routes
{
    // New routes beside Readarr's (#46): /researcher, /work, /version, /collection, /workfile
    [TestFixture]
    public class ApiRoutesFixture : TestBase
    {
        private static List<(string Controller, List<string> Routes)> ControllerRoutes()
        {
            return typeof(BookController).Assembly.GetTypes()
                .Where(t => !t.IsAbstract)
                .Select(t => (t.Name, t.GetCustomAttributes<V1ApiControllerAttribute>(false)
                    .Select(a => a.Template.Replace("[controller]", t.Name.Replace("Controller", string.Empty)).ToLowerInvariant())
                    .ToList()))
                .Where(c => c.Item2.Any())
                .ToList();
        }

        private static DirectoryInfo FindRepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "src")) && Directory.Exists(Path.Combine(dir.FullName, "frontend"))))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("Source tree not found next to the test binaries");
            }

            return dir;
        }

        [Test]
        public void every_deprecated_route_should_have_its_new_route_on_the_same_controller()
        {
            var deprecated = ControllerRoutes().SelectMany(c => c.Routes.Where(DeprecatedRoutes.IsDeprecated).Select(r => (c.Controller, Route: r, c.Routes))).ToList();

            deprecated.Select(d => d.Controller).Should().Contain(new[]
            {
                "AuthorController", "AuthorLookupController", "AuthorEditorController",
                "BookController", "BookLookupController", "BookEditorController",
                "EditionController", "SeriesController", "BookFileController"
            });

            foreach (var (controller, route, routes) in deprecated)
            {
                var prefix = DeprecatedRoutes.Replacements.Keys.Single(k => route == k || route.StartsWith(k + "/"));
                var expected = DeprecatedRoutes.Replacements[prefix] + route.Substring(prefix.Length);

                routes.Should().Contain(expected, $"{controller} answers on {route}");
            }
        }

        // /api/v2 sends /work/... to the controller for /book/..., so a new address needs the old one too
        [Test]
        public void every_new_route_should_have_the_old_one_on_the_same_controller()
        {
            foreach (var (controller, routes) in ControllerRoutes())
            {
                foreach (var (old, replacement) in DeprecatedRoutes.Replacements)
                {
                    foreach (var route in routes.Where(r => r == replacement || r.StartsWith(replacement + "/")))
                    {
                        routes.Should().Contain(old + route.Substring(replacement.Length), $"{controller} answers on {route}");
                    }
                }
            }
        }

        [Test]
        public void update_messages_should_keep_readarr_names_for_the_web_ui()
        {
            new TwoRoutesTestController().MessageName.Should().Be("book/editor");
            new DefaultRouteTestController().MessageName.Should().Be("test");
        }

        [TestCase("api/v1/book", true)]
        [TestCase("/api/v1/Book/{id}", true)]
        [TestCase("api/v1/book/lookup", true)]
        [TestCase("api/v1/bookfile/bulk", true)]
        [TestCase("api/v1/author/editor", true)]
        [TestCase("api/v1/series", true)]
        [TestCase("api/v1/bookshelf", false)]
        [TestCase("api/v1/work", false)]
        [TestCase("api/v1/researcher/{id}", false)]
        [TestCase("api/v1/authority", false)]
        public void should_deprecate_only_readarr_routes(string path, bool deprecated)
        {
            DeprecatedRoutes.IsDeprecated(path).Should().Be(deprecated);
        }

        [Test]
        public void api_description_should_list_new_routes_and_deprecate_old_ones()
        {
            var file = Path.Combine(FindRepoRoot().FullName, "src", "Scholarr.Api.V1", "openapi.json");
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            var paths = doc.RootElement.GetProperty("paths");

            bool AllDeprecated(string path) => paths.GetProperty(path).EnumerateObject()
                .All(op => op.Value.TryGetProperty("deprecated", out var d) && d.GetBoolean());

            bool NoneDeprecated(string path) => paths.GetProperty(path).EnumerateObject()
                .All(op => !op.Value.TryGetProperty("deprecated", out var d) || !d.GetBoolean());

            foreach (var path in new[] { "/api/v1/researcher", "/api/v1/work", "/api/v1/version", "/api/v1/collection", "/api/v1/workfile", "/api/v1/researcher/lookup", "/api/v1/work/editor", "/api/v1/bookshelf" })
            {
                NoneDeprecated(path).Should().BeTrue(path);
            }

            foreach (var path in new[] { "/api/v1/author", "/api/v1/book", "/api/v1/edition", "/api/v1/series", "/api/v1/bookfile", "/api/v1/author/lookup", "/api/v1/book/editor" })
            {
                AllDeprecated(path).Should().BeTrue(path);
            }
        }

        [V1ApiController("book/editor")]
        [V1ApiController("work/editor")]
        private class TwoRoutesTestController : RestControllerWithSignalR<TestResource, Work>
        {
            public TwoRoutesTestController()
                : base(new Mock<IBroadcastSignalRMessage>().Object)
            {
            }

            public string MessageName => Resource;

            protected override TestResource GetResourceById(int id) => null;
        }

        [V1ApiController]
        [V1ApiController("newname")]
        private class DefaultRouteTestController : RestControllerWithSignalR<TestResource, Work>
        {
            public DefaultRouteTestController()
                : base(new Mock<IBroadcastSignalRMessage>().Object)
            {
            }

            public string MessageName => Resource;

            protected override TestResource GetResourceById(int id) => null;
        }

        private class TestResource : RestResource
        {
            public override string ResourceName => "test";
        }
    }
}
