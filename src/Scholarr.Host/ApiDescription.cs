using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Scholarr.Host
{
    // How the code is turned into openapi.json. V1DescriptionFixture keeps that file up to date.
    public static class ApiDescription
    {
        public static void Configure(SwaggerGenOptions c)
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Version = "1.0.0",
                Title = "Scholarr",
                Description = "Scholarr API docs",
                License = new OpenApiLicense
                {
                    Name = "GPL-3.0",
                    Url = new Uri("https://github.com/nypoet/Scholarr/blob/main/LICENSE.md")
                }
            });

            var apiKeyHeader = new OpenApiSecurityScheme
            {
                Name = "X-Api-Key",
                Type = SecuritySchemeType.ApiKey,
                Scheme = "apiKey",
                Description = "Apikey passed as header",
                In = ParameterLocation.Header,
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "X-Api-Key"
                },
            };

            c.OperationFilter<DeprecatedRoutesOperationFilter>();

            c.AddSecurityDefinition("X-Api-Key", apiKeyHeader);

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                { apiKeyHeader, Array.Empty<string>() }
            });

            var apikeyQuery = new OpenApiSecurityScheme
            {
                Name = "apikey",
                Type = SecuritySchemeType.ApiKey,
                Scheme = "apiKey",
                Description = "Apikey passed as query parameter",
                In = ParameterLocation.Query,
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "apikey"
                },
            };

            c.AddServer(new OpenApiServer
            {
                Url = "{protocol}://{hostpath}",
                Variables = new Dictionary<string, OpenApiServerVariable>
                {
                    { "protocol", new OpenApiServerVariable { Default = "http", Enum = new List<string> { "http", "https" } } },
                    { "hostpath", new OpenApiServerVariable { Default = "localhost:7979" } }
                }
            });

            c.AddSecurityDefinition("apikey", apikeyQuery);

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                { apikeyQuery, Array.Empty<string>() }
            });

            c.DescribeAllParametersInCamelCase();
        }
    }
}
