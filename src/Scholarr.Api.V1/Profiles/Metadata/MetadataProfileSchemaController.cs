using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Http;

namespace Scholarr.Api.V1.Profiles.Metadata
{
    [V1ApiController("metadataprofile/schema")]
    public class MetadataProfileSchemaController : Controller
    {
        [HttpGet]
        public MetadataProfileResource GetAll()
        {
            var profile = new MetadataProfile
            {
                AllowedLanguages = "eng",
                SkipWorkTypes = MetadataProfileService.DefaultSkipWorkTypes.ToList()
            };

            return profile.ToResource();
        }
    }
}
