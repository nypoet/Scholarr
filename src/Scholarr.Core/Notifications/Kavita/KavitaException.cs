using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Kavita;

public class KavitaException : ScholarrException
{
    public KavitaException(string message)
        : base(message)
    {
    }

    public KavitaException(string message, params object[] args)
        : base(message, args)
    {
    }
}
