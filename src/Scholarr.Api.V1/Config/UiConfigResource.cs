using Scholarr.Core.Configuration;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Config
{
    public class UiConfigResource : RestResource
    {
        //Calendar
        public int FirstDayOfWeek { get; set; }
        public string CalendarWeekColumnHeader { get; set; }

        //Dates
        public string ShortDateFormat { get; set; }
        public string LongDateFormat { get; set; }
        public string TimeFormat { get; set; }
        public bool ShowRelativeDates { get; set; }

        public bool EnableColorImpairedMode { get; set; }
        public int UILanguage { get; set; }
        public string Theme { get; set; }
        public PaperCardDesign PaperCardDesign { get; set; }
        public bool ShowFiguresOnCards { get; set; }

        //Researchers
        public bool ShowResearcherCitations { get; set; }
        public bool ShowResearcherHIndex { get; set; }
        public bool ShowResearcherI10Index { get; set; }
        public bool ShowResearcherInstitution { get; set; }
    }

    public static class UiConfigResourceMapper
    {
        public static UiConfigResource ToResource(IConfigFileProvider config, IConfigService model)
        {
            return new UiConfigResource
            {
                FirstDayOfWeek = model.FirstDayOfWeek,
                CalendarWeekColumnHeader = model.CalendarWeekColumnHeader,

                ShortDateFormat = model.ShortDateFormat,
                LongDateFormat = model.LongDateFormat,
                TimeFormat = model.TimeFormat,
                ShowRelativeDates = model.ShowRelativeDates,

                EnableColorImpairedMode = model.EnableColorImpairedMode,
                UILanguage = model.UILanguage,

                Theme = config.Theme,
                PaperCardDesign = model.PaperCardDesign,
                ShowFiguresOnCards = model.ShowFiguresOnCards,

                ShowResearcherCitations = model.ShowResearcherCitations,
                ShowResearcherHIndex = model.ShowResearcherHIndex,
                ShowResearcherI10Index = model.ShowResearcherI10Index,
                ShowResearcherInstitution = model.ShowResearcherInstitution
            };
        }
    }
}
