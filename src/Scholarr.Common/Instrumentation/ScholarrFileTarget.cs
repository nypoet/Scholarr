using System.Text;
using NLog;
using NLog.Targets;

namespace Scholarr.Common.Instrumentation
{
    public class ScholarrFileTarget : FileTarget
    {
        protected override void RenderFormattedMessage(LogEventInfo logEvent, StringBuilder target)
        {
            var result = CleanseLogMessage.Cleanse(Layout.Render(logEvent));
            target.Append(result);
        }
    }
}
