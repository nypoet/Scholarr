using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Books.Commands
{
    // Queued after each researcher's refresh. Runs alone, because a refresh or an arXiv answer being
    // saved at the same time could undo half of a merge.
    public class MergePreprintsCommand : Command
    {
        public override bool IsExclusive => true;

        public override string CompletionMessage => null;
    }
}
