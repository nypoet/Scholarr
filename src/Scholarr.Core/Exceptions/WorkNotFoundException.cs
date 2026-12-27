using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Exceptions
{
    public class WorkNotFoundException : ScholarrException
    {
        public string ForeignWorkId { get; set; }

        public WorkNotFoundException(string foreignWorkId)
            : base($"Book with id {foreignWorkId} was not found, it may have been removed from metadata server.")
        {
            ForeignWorkId = foreignWorkId;
        }

        public WorkNotFoundException(string foreignWorkId, string message, params object[] args)
            : base(message, args)
        {
            ForeignWorkId = foreignWorkId;
        }

        public WorkNotFoundException(string foreignWorkId, string message)
            : base(message)
        {
            ForeignWorkId = foreignWorkId;
        }
    }
}
