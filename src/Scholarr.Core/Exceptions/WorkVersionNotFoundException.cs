using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Exceptions
{
    public class WorkVersionNotFoundException : ScholarrException
    {
        public string ForeignVersionId { get; set; }

        public WorkVersionNotFoundException(string foreignWorkVersionId)
            : base($"Version with id {foreignWorkVersionId} was not found, it may have been removed from metadata server.")
        {
            ForeignVersionId = foreignWorkVersionId;
        }

        public WorkVersionNotFoundException(string foreignWorkVersionId, string message, params object[] args)
            : base(message, args)
        {
            ForeignVersionId = foreignWorkVersionId;
        }

        public WorkVersionNotFoundException(string foreignWorkVersionId, string message)
            : base(message)
        {
            ForeignVersionId = foreignWorkVersionId;
        }
    }
}
