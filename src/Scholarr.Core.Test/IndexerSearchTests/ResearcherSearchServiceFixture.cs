using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class ResearcherSearchServiceFixture : CoreTest<ResearcherSearchService>
    {
        private Researcher _researcher;

        [SetUp]
        public void Setup()
        {
            _researcher = new Researcher();

            Mocker.GetMock<IResearcherService>()
                .Setup(s => s.GetResearcher(It.IsAny<int>()))
                .Returns(_researcher);

            Mocker.GetMock<ISearchForReleases>()
                .Setup(s => s.ResearcherSearch(_researcher.Id, false, true, false))
                .Returns(Task.FromResult(new List<DownloadDecision>()));

            Mocker.GetMock<IProcessDownloadDecisions>()
                .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                .Returns(Task.FromResult(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>())));
        }

        [Test]
        public void should_only_include_monitored_works()
        {
            _researcher.Works = new List<Work>
            {
                new Work { Monitored = false },
                new Work { Monitored = true }
            };

            Subject.Execute(new ResearcherSearchCommand { ResearcherId = _researcher.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.ResearcherSearch(_researcher.Id, false, true, false),
                    Times.Exactly(_researcher.Works.Value.Count(s => s.Monitored)));
        }
    }
}
