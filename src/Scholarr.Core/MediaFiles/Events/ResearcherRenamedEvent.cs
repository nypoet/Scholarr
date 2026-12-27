using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class ResearcherRenamedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public List<RenamedWorkFile> RenamedFiles { get; private set; }

        public ResearcherRenamedEvent(Researcher researcher, List<RenamedWorkFile> renamedFiles)
        {
            Researcher = researcher;
            RenamedFiles = renamedFiles;
        }
    }
}
