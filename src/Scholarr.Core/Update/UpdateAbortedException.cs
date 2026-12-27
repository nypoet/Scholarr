using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Update
{
    public class UpdateFailedException : NzbDroneException
    {
        public UpdateFailedException(string message, params object[] args)
            : base(message, args)
        {
        }

        public UpdateFailedException(string message)
            : base(message)
        {
        }
    }
}
