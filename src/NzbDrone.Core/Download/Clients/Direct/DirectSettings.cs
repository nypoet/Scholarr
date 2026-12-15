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

        // #69: on by default; needs an OpenAlex API key (Settings -> Metadata)
        [FieldDefinition(1, Label = "DirectUseOpenAlexCachedCopy", Type = FieldType.Checkbox, HelpText = "DirectUseOpenAlexCachedCopyHelpText")]
        public bool UseOpenAlexCachedCopy { get; set; } = true;

        // #76: off by default; over plain http someone on the network path could swap the file
        [FieldDefinition(2, Label = "DirectAllowPlainHttp", Type = FieldType.Checkbox, HelpText = "DirectAllowPlainHttpHelpText")]
        public bool AllowPlainHttp { get; set; }

        // #77: on by default; www.mdpi.com refuses Scholarr, its undocumented file server doesn't
        [FieldDefinition(3, Label = "DirectUseMdpiFileServer", Type = FieldType.Checkbox, HelpText = "DirectUseMdpiFileServerHelpText")]
        public bool UseMdpiFileServer { get; set; } = true;

        // #78: on by default; a free, keyless fallback before OpenAlex's paid cache
        [FieldDefinition(4, Label = "DirectUseCrossrefLinks", Type = FieldType.Checkbox, HelpText = "DirectUseCrossrefLinksHelpText")]
        public bool UseCrossrefLinks { get; set; } = true;

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
