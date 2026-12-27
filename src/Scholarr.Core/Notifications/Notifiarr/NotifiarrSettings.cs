using FluentValidation;
using Scholarr.Core.Annotations;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Validation;

namespace Scholarr.Core.Notifications.Notifiarr
{
    public class NotifiarrSettingsValidator : AbstractValidator<NotifiarrSettings>
    {
        public NotifiarrSettingsValidator()
        {
            RuleFor(c => c.APIKey).NotEmpty();
        }
    }

    public class NotifiarrSettings : IProviderConfig
    {
        private static readonly NotifiarrSettingsValidator Validator = new NotifiarrSettingsValidator();

        [FieldDefinition(0, Label = "API Key", Privacy = PrivacyLevel.ApiKey, HelpText = "Your API key from your profile", HelpLink = "https://notifiarr.com")]
        public string APIKey { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
