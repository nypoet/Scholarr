using NzbDrone.Core.DecisionEngine;

namespace NzbDrone.Core.MediaFiles.BookImport
{
    // A file that isn't what its name says, is damaged or too big (#65). A download whose files are all
    // refused for this reason is marked failed, so the release is blocklisted and another one is tried.
    public class InvalidFileRejection : Rejection
    {
        public InvalidFileRejection(string reason)
            : base(reason)
        {
        }
    }
}
