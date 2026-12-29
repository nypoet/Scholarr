using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Zotero
{
    public class ZoteroException : ScholarrException
    {
        public ZoteroException(string message, params object[] args)
            : base(message, args)
        {
        }

        public ZoteroException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
