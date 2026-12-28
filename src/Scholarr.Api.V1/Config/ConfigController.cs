using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.ApiNames;
using Scholarr.Core.Configuration;
using Scholarr.Http.REST;
using Scholarr.Http.REST.Attributes;

namespace Scholarr.Api.V1.Config
{
    public abstract class ConfigController<TResource> : RestController<TResource>
        where TResource : RestResource, new()
    {
        protected readonly IConfigService _configService;

        protected ConfigController(IConfigService configService)
        {
            _configService = configService;
        }

        protected override TResource GetResourceById(int id)
        {
            return GetConfig();
        }

        [HttpGet]
        public TResource GetConfig()
        {
            var resource = ToResource(_configService);
            resource.Id = 1;

            return resource;
        }

        [RestPutById]
        public virtual ActionResult<TResource> SaveConfig(TResource resource)
        {
            var dictionary = resource.GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .ToDictionary(prop => NameTranslator.ToV2.Field(prop.Name), prop => prop.GetValue(resource, null));

            _configService.SaveConfigDictionary(dictionary);

            return Accepted(resource.Id);
        }

        protected abstract TResource ToResource(IConfigService model);
    }
}
