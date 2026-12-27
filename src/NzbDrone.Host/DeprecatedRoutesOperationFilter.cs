using Microsoft.OpenApi.Models;
using Scholarr.Http;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NzbDrone.Host
{
    // Marks Readarr's routes deprecated in the API description; the new routes replace them (#46)
    public class DeprecatedRoutesOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (DeprecatedRoutes.IsDeprecated(context.ApiDescription.RelativePath))
            {
                operation.Deprecated = true;
            }
        }
    }
}
