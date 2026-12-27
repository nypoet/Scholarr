using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Exceptions
{
    public class WorkVersionNotFoundException : ScholarrException
    {
        public string ForeignEditionId { get; set; }

        public WorkVersionNotFoundException(string foreignWorkVersionId)
            : base($"Edition with id {foreignWorkVersionId} was not found, it may have been removed from metadata server.")
        {
            ForeignEditionId = foreignWorkVersionId;
        }

        public WorkVersionNotFoundException(string foreignWorkVersionId, string message, params object[] args)
            : base(message, args)
        {
            ForeignEditionId = foreignWorkVersionId;
        }

        public WorkVersionNotFoundException(string foreignWorkVersionId, string message)
            : base(message)
        {
            ForeignEditionId = foreignWorkVersionId;
        }
    }
}
