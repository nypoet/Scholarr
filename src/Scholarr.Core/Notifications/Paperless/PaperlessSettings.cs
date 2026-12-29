using FluentValidation;
using Scholarr.Core.Annotations;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;

namespace Scholarr.Core.Notifications.Paperless
{
    public enum PaperlessFiledUnder
    {
        [FieldOption("The journal", Hint = "")]
        Journal,

        [FieldOption("The first author", Hint = "")]
        FirstAuthor,

        [FieldOption("The researcher in Scholarr", Hint = "")]
        Researcher,

        [FieldOption("Nobody", Hint = "")]
        Nobody
    }

    public class PaperlessSettingsValidator : AbstractValidator<PaperlessSettings>
    {
        public PaperlessSettingsValidator()
        {
            RuleFor(s => s.BaseUrl).ValidRootUrl();
            RuleFor(s => s.ApiKey).NotEmpty();
        }
    }

    public class PaperlessSettings : IProviderConfig
    {
        private static readonly PaperlessSettingsValidator Validator = new ();

        [FieldDefinition(0, Label = "Address", HelpText = "Where you open Paperless-ngx, such as http://192.0.2.20:8000")]
        public string BaseUrl { get; set; }

        [FieldDefinition(1, Label = "API Token", Type = FieldType.Password, Privacy = PrivacyLevel.ApiKey, HelpText = "In Paperless-ngx, click your name at the top right, then My Profile")]
        public string ApiKey { get; set; }

        [FieldDefinition(2, Label = "Filed Under", Type = FieldType.Select, SelectOptions = typeof(PaperlessFiledUnder), HelpText = "Who a paper comes from, which Paperless-ngx calls the correspondent")]
        public int FiledUnder { get; set; } = (int)PaperlessFiledUnder.Journal;

        [FieldDefinition(3, Label = "Document Tag", HelpText = "A tag that each paper gets in Paperless-ngx. Leave empty for none")]
        public string DocumentTag { get; set; }

        public ScholarrValidationResult Validate()
        {
            return new ScholarrValidationResult(Validator.Validate(this));
        }
    }
}
