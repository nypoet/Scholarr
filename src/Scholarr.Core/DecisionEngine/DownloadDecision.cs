using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine
{
    public class DownloadDecision
    {
        public RemoteWork RemoteWork { get; private set; }
        public IEnumerable<Rejection> Rejections { get; private set; }

        public bool Approved => !Rejections.Any();

        public bool TemporarilyRejected
        {
            get
            {
                return Rejections.Any() && Rejections.All(r => r.Type == RejectionType.Temporary);
            }
        }

        public bool Rejected
        {
            get
            {
                return Rejections.Any() && Rejections.Any(r => r.Type == RejectionType.Permanent);
            }
        }

        public DownloadDecision(RemoteWork work, params Rejection[] rejections)
        {
            RemoteWork = work;
            Rejections = rejections.ToList();
        }

        public override string ToString()
        {
            if (Approved)
            {
                return "[OK] " + RemoteWork;
            }

            return "[Rejected " + Rejections.Count() + "]" + RemoteWork;
        }
    }
}
