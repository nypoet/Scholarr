using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;

namespace NzbDrone.Core.Download.Clients.Direct
{
    public class DirectSettingsValidator : AbstractValidator<DirectSettings>
    {
        public DirectSettingsValidator()
        {
            RuleFor(c => c.DownloadFolder).IsValidPath().When(c => !string.IsNullOrWhiteSpace(c.DownloadFolder));
        }
    }

    public class DirectSettings : IProviderConfig
    {
        private static readonly DirectSettingsValidator Validator = new ();

        [FieldDefinition(0, Label = "DirectDownloadFolder", Type = FieldType.Path, HelpText = "DirectDownloadFolderHelpText")]
        public string DownloadFolder { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
