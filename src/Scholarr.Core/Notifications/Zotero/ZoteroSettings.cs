using FluentValidation;
using Scholarr.Core.Annotations;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;

namespace Scholarr.Core.Notifications.Zotero
{
    public class ZoteroSettingsValidator : AbstractValidator<ZoteroSettings>
    {
        public ZoteroSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.ApiKey).NotEmpty();
        }
    }

    public class ZoteroSettings : IProviderConfig
    {
        private static readonly ZoteroSettingsValidator Validator = new ();

        // Zotero's own server; tests use another
        [FieldDefinition(0, Label = "URL", Hidden = HiddenType.Hidden)]
        public string BaseUrl { get; set; } = "https://api.zotero.org";

        [FieldDefinition(1, Label = "API Key", Type = FieldType.Password, Privacy = PrivacyLevel.ApiKey, HelpText = "Make one on zotero.org under Settings, Security. It needs library access and write access", HelpLink = "https://www.zotero.org/settings/keys/new")]
        public string ApiKey { get; set; }

        // "users/123" or "groups/45", and a collection's key after another slash; empty is the user's own library
        [FieldDefinition(2, Label = "Add To", Type = FieldType.Select, SelectOptionsProviderAction = "getLibraries", HelpText = "Your library, a group's, or a collection in one. The list appears once the key is filled in")]
        public string Library { get; set; } = "";

        public ScholarrValidationResult Validate()
        {
            return new ScholarrValidationResult(Validator.Validate(this));
        }
    }
}
