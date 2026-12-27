using System.Text;
using NLog;
using NLog.Layouts;

namespace Scholarr.Common.Instrumentation
{
    // Removes secrets from lines that leave the app: the console, which is a container's log, and syslog (#138)
    public class CleansingLayout : SimpleLayout
    {
        public CleansingLayout(string format)
            : base(format)
        {
        }

        protected override void RenderFormattedMessage(LogEventInfo logEvent, StringBuilder target)
        {
            var line = new StringBuilder();
            base.RenderFormattedMessage(logEvent, line);
            target.Append(CleanseLogMessage.Cleanse(line.ToString()));
        }
    }
}
