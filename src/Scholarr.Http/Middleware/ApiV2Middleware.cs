using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Scholarr.Common.ApiNames;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Citations;

namespace Scholarr.Http.Middleware
{
    // /api/v2 is /api/v1 with Scholarr's own names (#128). A v2 request is turned into a v1 request,
    // and the names in its answer are turned back.
    public class ApiV2Middleware
    {
        private const string V1 = "/api/v1";
        private const string V2 = "/api/v2";

        private readonly RequestDelegate _next;

        public ApiV2Middleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var request = context.Request;

            if (!request.Path.StartsWithSegments(V2, StringComparison.OrdinalIgnoreCase, out var rest))
            {
                await _next(context);
                return;
            }

            var route = NameTranslator.ToV1.Route(rest.Value ?? string.Empty);

            if (route == null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            var path = request.Path;
            var body = context.Response.Body;
            var commands = rest.StartsWithSegments("/command", StringComparison.OrdinalIgnoreCase) ||
                           rest.StartsWithSegments("/system/task", StringComparison.OrdinalIgnoreCase);
            using var answer = new MemoryStream();

            request.Path = V1 + route;
            request.QueryString = Query(request.Query);
            await TranslateRequest(request, commands);
            context.Response.Body = answer;

            try
            {
                await _next(context);
            }
            finally
            {
                context.Response.Body = body;

                // For the log
                request.Path = path;
            }

            await TranslateAnswer(context.Response, answer, commands);
        }

        private static QueryString Query(IQueryCollection query)
        {
            var translated = new QueryBuilder();

            foreach (var (name, values) in query)
            {
                var other = NameTranslator.ToV1.Field(name);

                if (other != null)
                {
                    translated.Add(other, name.EqualsIgnoreCase("sortKey") ? values.Select(NameTranslator.ToV1.SortKey) : values);
                }
            }

            return translated.ToQueryString();
        }

        private static async Task TranslateRequest(HttpRequest request, bool commands)
        {
            if (!IsJson(request.ContentType))
            {
                return;
            }

            var body = new MemoryStream();
            await request.Body.CopyToAsync(body);
            var json = body.ToArray();

            try
            {
                json = NameTranslator.ToV1.Json(json, commands);
            }
            catch (JsonException)
            {
                // The usual answer for broken JSON
            }

            request.Body = new MemoryStream(json);
            request.ContentLength = json.Length;
        }

        private static async Task TranslateAnswer(HttpResponse response, MemoryStream answer, bool commands)
        {
            if (response.Headers.TryGetValue("Location", out var location))
            {
                var at = location.ToString().IndexOf(V1 + "/", StringComparison.OrdinalIgnoreCase);

                if (at >= 0)
                {
                    response.Headers["Location"] = location.ToString().Substring(0, at) + V2 + NameTranslator.ToV2.Route(location.ToString().Substring(at + V1.Length));
                }
            }

            if (answer.Length == 0)
            {
                return;
            }

            var bytes = answer.ToArray();

            if (IsJson(response.ContentType) && !IsCitations(response.ContentType))
            {
                bytes = NameTranslator.ToV2.Json(bytes, commands);
                response.ContentLength = bytes.Length;
            }

            await response.Body.WriteAsync(bytes);
        }

        // A file in a standard of its own, whose "author" must stay (#53)
        private static bool IsCitations(string contentType)
        {
            return contentType.StartsWith(CslItem.MediaType, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsJson(string contentType)
        {
            var type = contentType?.Split(';')[0].Trim();

            return type != null && (type.EqualsIgnoreCase("application/json") || type.EqualsIgnoreCase("text/json") || type.EndsWith("+json", StringComparison.OrdinalIgnoreCase));
        }
    }
}
