using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.Serializer;

namespace Scholarr.Api.Test.Contract
{
    // Describes the JSON of a type without the names of our own classes, so renaming a class changes
    // nothing here and renaming a field does. A class is named after the first place it is used.
    public class JsonShapes
    {
        private readonly Dictionary<Type, string> _labels = new ();
        private readonly Queue<Type> _waiting = new ();

        public string Describe(Type type, string place)
        {
            type = Unwrap(type);

            if (type == typeof(object) || typeof(IActionResult).IsAssignableFrom(type))
            {
                return "any";
            }

            if (type.IsEnum)
            {
                // Webhooks send some of theirs as they are written
                var asWritten = type.GetCustomAttribute<Newtonsoft.Json.JsonConverterAttribute>() != null;

                return "enum(" + string.Join("|", Enum.GetNames(type).Select(n => asWritten ? n : V1EnumConverter.OldName(n) ?? JsonNamingPolicy.CamelCase.ConvertName(n))) + ")";
            }

            if (type.GetCustomAttribute<JsonConverterAttribute>() != null)
            {
                return "any";
            }

            var dictionary = Generic(type, typeof(IDictionary<,>));

            if (dictionary != null)
            {
                return "map of " + Describe(dictionary[1], place + ".*");
            }

            var list = type == typeof(string) ? null : Generic(type, typeof(IEnumerable<>));

            if (list != null)
            {
                return Describe(list[0], place) + "[]";
            }

            if (type.Namespace == "System" || typeof(IEnumerable).IsAssignableFrom(type))
            {
                return JsonNamingPolicy.CamelCase.ConvertName(type.Name);
            }

            if (!_labels.ContainsKey(type))
            {
                _labels[type] = $"<{place}>";
                _waiting.Enqueue(type);
            }

            return _labels[type];
        }

        // Every class used so far, with its fields
        public IEnumerable<string> Classes()
        {
            while (_waiting.TryDequeue(out var type))
            {
                var label = _labels[type];

                yield return string.Empty;
                yield return label;

                foreach (var (name, property) in Properties(type))
                {
                    yield return $"  {name}: {Describe(property, label.Trim('<', '>') + "." + name)}";
                }
            }
        }

        public static IEnumerable<(string Name, Type Type)> Properties(Type type)
        {
            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetMethod?.IsPublic == true && p.GetIndexParameters().Length == 0)
                .Where(p => p.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition != JsonIgnoreCondition.Always)
                .Select(p => (Name: p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(p.Name), p.PropertyType))
                .OrderBy(p => p.Name, StringComparer.Ordinal);
        }

        private static Type Unwrap(Type type)
        {
            if (type.IsGenericType && (type.GetGenericTypeDefinition().Name is "Task`1" or "ActionResult`1" or "Nullable`1" or "LazyLoaded`1"))
            {
                return Unwrap(type.GetGenericArguments()[0]);
            }

            return type;
        }

        private static Type[] Generic(Type type, Type definition)
        {
            return type.GetInterfaces().Append(type)
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == definition)?
                .GetGenericArguments();
        }
    }
}
