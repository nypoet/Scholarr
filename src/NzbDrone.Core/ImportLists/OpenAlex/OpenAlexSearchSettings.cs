using System;
using System.Globalization;
using System.Linq;
using System.Web;
using FluentValidation;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.OpenAlex
{
    public class OpenAlexSearchSettingsValidator : AbstractValidator<OpenAlexSearchSettings>
    {
        public OpenAlexSearchSettingsValidator()
        {
            RuleFor(s => s.Words)
                .Must((s, _) => s.Words.IsNotNullOrWhiteSpace() || s.Journal.IsNotNullOrWhiteSpace() || s.Institution.IsNotNullOrWhiteSpace() || s.Link.IsNotNullOrWhiteSpace())
                .WithMessage("Fill in at least one of Words, Journal, Institution and OpenAlex Link");

            RuleFor(s => s.Link)
                .Must(link => OpenAlexSearchLink.Parse(link) != null)
                .When(s => s.Link.IsNotNullOrWhiteSpace())
                .WithMessage("This is not a search for works. Search for works on openalex.org and copy the address, such as https://openalex.org/works?filter=type:article");

            RuleFor(s => s.Link)
                .Must(link => !link.Contains("api_key", StringComparison.OrdinalIgnoreCase))
                .When(s => s.Link.IsNotNullOrWhiteSpace())
                .WithMessage("Remove your API key from the link. Scholarr uses the key in Settings > Metadata");

            RuleFor(s => s.PublishedSince)
                .Must(date => DateTime.TryParseExact(date?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .WithMessage("Enter a date as year-month-day, such as 2026-12-01");

            RuleFor(s => s.MaxPapers).InclusiveBetween(1, 1000);
        }
    }

    public class OpenAlexSearchSettings : IImportListSettings
    {
        private static readonly OpenAlexSearchSettingsValidator Validator = new ();

        public OpenAlexSearchSettings()
        {
            BaseUrl = OpenAlexProxy.BaseUrl;
            PublishedSince = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            ListWorks = (int)OpenAlexListWorks.Added;
            MaxPapers = 100;
        }

        public string BaseUrl { get; set; }

        [FieldDefinition(0, Label = "Words", HelpText = "Words in the title or abstract. Put a phrase in quotes. A paper must match everything you fill in here and below", Placeholder = "\"smart contract\" security")]
        public string Words { get; set; }

        [FieldDefinition(1, Label = "Journal", HelpText = "Name or ISSN of a journal, conference or repository", Placeholder = "IEEE Transactions on Information Forensics and Security")]
        public string Journal { get; set; }

        [FieldDefinition(2, Label = "Institution", HelpText = "A university, company or lab that one of the authors belongs to", Placeholder = "Fordham University")]
        public string Institution { get; set; }

        [FieldDefinition(3, Label = "OpenAlex Link", HelpText = "For more filters, search for works on openalex.org and paste the address here", Placeholder = "https://openalex.org/works?filter=...")]
        public string Link { get; set; }

        [FieldDefinition(4, Label = "Published Since", HelpText = "Only papers published on or after this date, as year-month-day")]
        public string PublishedSince { get; set; }

        [FieldDefinition(5, Label = "What to Add", Type = FieldType.Select, SelectOptions = typeof(OpenAlexListWorks), HelpText = "Each paper is filed under a researcher. Researchers already in your library keep their own Works to List setting")]
        public int ListWorks { get; set; }

        [FieldDefinition(6, Label = "Most Papers per Check", Type = FieldType.Number, HelpText = "Scholarr checks once a day and adds the newest papers first. The rest follow at later checks")]
        public int MaxPapers { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }

    // The same values as Books.ListWorksTypes
    public enum OpenAlexListWorks
    {
        [FieldOption("Only the matching paper", Hint = "")]
        Added = 1,

        [FieldOption("The researcher with all works", Hint = "")]
        All = 0
    }

    // The search in an address copied from openalex.org or api.openalex.org
    public class OpenAlexSearchLink
    {
        private static readonly string[] Hosts = { "openalex.org", "www.openalex.org", "api.openalex.org" };

        public string Filter { get; private set; }
        public string Search { get; private set; }

        // Null when the address is not a search for works
        public static OpenAlexSearchLink Parse(string link)
        {
            if (!Uri.TryCreate(link?.Trim(), UriKind.Absolute, out var uri) ||
                !Hosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase) ||
                uri.AbsolutePath.TrimEnd('/') != "/works")
            {
                return null;
            }

            var query = HttpUtility.ParseQueryString(uri.Query);
            var parsed = new OpenAlexSearchLink { Filter = query["filter"]?.Trim(), Search = query["search"]?.Trim() };

            return parsed.Filter.IsNullOrWhiteSpace() && parsed.Search.IsNullOrWhiteSpace() ? null : parsed;
        }
    }
}
