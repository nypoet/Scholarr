using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Extensions;
using NUnit.Framework;
using Scholarr.Api.V1.System;
using Scholarr.Common.Serializer;
using Scholarr.Host;
using Scholarr.Http.Frontend;
using Scholarr.Test.Common;
using Swashbuckle.AspNetCore.Swagger;

namespace Scholarr.App.Test
{
    // openapi.json is made from the code. After a change to the API, run this test with
    // UPDATE_V1_DESCRIPTION=1, then V2DescriptionFixture with UPDATE_V2_DESCRIPTION=1.
    [TestFixture]
    public class V1DescriptionFixture : TestBase
    {
        [Test]
        public void the_description_should_follow_the_code()
        {
            var file = Path.Combine(FindSource(), "Scholarr.Api.V1", "openapi.json");
            var expected = Describe();

            if (Environment.GetEnvironmentVariable("UPDATE_V1_DESCRIPTION") == "1")
            {
                File.WriteAllText(file, expected);
            }

            var saved = File.ReadAllText(file).Replace("\r", string.Empty).Split('\n');
            var changed = expected.Split('\n').Except(saved).Concat(saved.Except(expected.Split('\n'))).Take(5);

            (string.Join('\n', saved) == expected).Should().BeTrue("openapi.json must be written again, see above. Different: {0}", string.Join(" ", changed));
        }

        private static string Describe()
        {
            using var host = new HostBuilder().ConfigureWebHost(web => web
                .UseKestrel()
                .Configure(_ => { })
                .ConfigureServices(services =>
                {
                    services.AddRouting(options => options.LowercaseUrls = true);
                    services.AddControllers()
                        .AddApplicationPart(typeof(SystemController).Assembly)
                        .AddApplicationPart(typeof(StaticResourceController).Assembly)
                        .AddJsonOptions(options => STJson.ApplySerializerSettings(options.JsonSerializerOptions));
                    services.AddSwaggerGen(ApiDescription.Configure);
                })).Build();

            var description = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

            return description.SerializeAsJson(OpenApiSpecVersion.OpenApi3_0).Replace("\r", string.Empty) + "\n";
        }

        private static string FindSource()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "Scholarr.Api.V1")))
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
