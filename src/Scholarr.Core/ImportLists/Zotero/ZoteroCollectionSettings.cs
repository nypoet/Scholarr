using FluentValidation;
using Scholarr.Core.Annotations;
using Scholarr.Core.ImportLists.OpenAlex;
using Scholarr.Core.Validation;

namespace Scholarr.Core.ImportLists.Zotero
{
    public class ZoteroCollectionSettingsValidator : AbstractValidator<ZoteroCollectionSettings>
    {
        public ZoteroCollectionSettingsValidator()
        {
            RuleFor(s => s.ApiKey).NotEmpty();
            RuleFor(s => s.Collection).Matches("^(users|groups)/[0-9]+/[A-Z0-9]+$").WithMessage("Choose a collection");
        }
    }

    public class ZoteroCollectionSettings : IImportListSettings
    {
        private static readonly ZoteroCollectionSettingsValidator Validator = new ();

        // Zotero's own server; tests use another
        [FieldDefinition(0, Label = "URL", Hidden = HiddenType.Hidden)]
        public string BaseUrl { get; set; } = "https://api.zotero.org";

        [FieldDefinition(1, Label = "API Key", Type = FieldType.Password, Privacy = PrivacyLevel.ApiKey, HelpText = "Make one on zotero.org under Settings, Security. Library access is enough; it needs no write access", HelpLink = "https://www.zotero.org/settings/keys/new")]
        public string ApiKey { get; set; }

        // "users/123/COLL" or "groups/45/COLL"
        [FieldDefinition(2, Label = "Collection", Type = FieldType.Select, SelectOptionsProviderAction = "getCollections", HelpText = "Papers in its sub-collections are not included. The list appears once the key is filled in")]
        public string Collection { get; set; } = "";

        [FieldDefinition(3, Label = "Add Papers Already There", Type = FieldType.Checkbox, HelpText = "Otherwise only papers that you put in the collection from now on are added")]
        public bool AddExisting { get; set; } = true;

        [FieldDefinition(4, Label = "What to Add", Type = FieldType.Select, SelectOptions = typeof(OpenAlexListWorks), HelpText = "Each paper is filed under a researcher. Researchers already in your library keep their own Works to List setting")]
        public int ListWorks { get; set; } = (int)OpenAlexListWorks.Added;

        public ScholarrValidationResult Validate()
        {
            return new ScholarrValidationResult(Validator.Validate(this));
        }
    }
}
