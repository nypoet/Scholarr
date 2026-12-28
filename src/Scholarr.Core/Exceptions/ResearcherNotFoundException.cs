using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Exceptions
{
    public class ResearcherNotFoundException : ScholarrException
    {
        public string ForeignResearcherId { get; set; }

        public ResearcherNotFoundException(string foreignResearcherId)
            : base($"Researcher with id {foreignResearcherId} was not found, it may have been removed from the metadata server.")
        {
            ForeignResearcherId = foreignResearcherId;
        }

        public ResearcherNotFoundException(string foreignResearcherId, string message, params object[] args)
            : base(message, args)
        {
            ForeignResearcherId = foreignResearcherId;
        }

        public ResearcherNotFoundException(string foreignResearcherId, string message)
            : base(message)
        {
            ForeignResearcherId = foreignResearcherId;
        }
    }
}
