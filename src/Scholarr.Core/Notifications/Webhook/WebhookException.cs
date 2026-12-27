using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookException : ScholarrException
    {
        public WebhookException(string message)
            : base(message)
        {
        }

        public WebhookException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
