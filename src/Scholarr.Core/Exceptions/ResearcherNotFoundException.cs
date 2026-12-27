using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Exceptions
{
    public class ResearcherNotFoundException : ScholarrException
    {
        public string ForeignAuthorId { get; set; }

        public ResearcherNotFoundException(string foreignResearcherId)
            : base($"Author with id {foreignResearcherId} was not found, it may have been removed from the metadata server.")
        {
            ForeignAuthorId = foreignResearcherId;
        }

        public ResearcherNotFoundException(string foreignResearcherId, string message, params object[] args)
            : base(message, args)
        {
            ForeignAuthorId = foreignResearcherId;
        }

        public ResearcherNotFoundException(string foreignResearcherId, string message)
            : base(message)
        {
            ForeignAuthorId = foreignResearcherId;
        }
    }
}
