using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Blocklisting;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Download.History;
using Scholarr.Core.History;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    // #93: what is stored per researcher follows a work to its new home, the rest stays
    [TestFixture]
    public class WorksHandedOverFixture : DbTest
    {
        private Work _shared;
        private Work _own;
        private WorksHandedOverEvent _event;

        [SetUp]
        public void Setup()
        {
            _own = GivenWork("W1");
            _shared = GivenWork("W2");
            _event = new WorksHandedOverEvent(new List<Work> { _shared }, new Researcher { Id = 1 }, new Researcher { Id = 2, ResearcherMetadataId = 20 });

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());
            Mocker.SetConstant<IHistoryService>(Mocker.Resolve<HistoryService>());
            Mocker.SetConstant<IDownloadHistoryRepository>(Mocker.Resolve<DownloadHistoryRepository>());
            Mocker.SetConstant<IBlocklistRepository>(Mocker.Resolve<BlocklistRepository>());

            foreach (var work in new[] { _own, _shared })
            {
                Db.Insert(new EntityHistory { ResearcherId = 1, WorkId = work.Id, DownloadId = work.Title, SourceTitle = work.Title, Date = DateTime.UtcNow, Quality = new QualityModel(Quality.PDF) });
                Db.Insert(new DownloadHistory { ResearcherId = 1, DownloadId = work.Title, SourceTitle = work.Title, Date = DateTime.UtcNow });
                Db.Insert(new Blocklist { ResearcherId = 1, WorkIds = new List<int> { work.Id }, SourceTitle = work.Title, Date = DateTime.UtcNow, Quality = new QualityModel(Quality.PDF) });
            }
        }

        private Work GivenWork(string id)
        {
            var work = new Work { ResearcherMetadataId = 10, ForeignWorkId = id, TitleSlug = id, Title = id, CleanTitle = id, Citekey = id.ToLowerInvariant() };
            Db.Insert(work);

            return work;
        }

        [Test]
        public void history_downloads_and_blocklist_should_follow_the_work()
        {
            Mocker.Resolve<HistoryService>().Handle(_event);
            Mocker.Resolve<DownloadHistoryService>().Handle(_event);
            Mocker.Resolve<BlocklistService>().Handle(_event);

            Db.All<EntityHistory>().ToDictionary(h => h.SourceTitle, h => h.ResearcherId).Should().Equal(new Dictionary<string, int> { { "W1", 1 }, { "W2", 2 } });
            Db.All<DownloadHistory>().ToDictionary(h => h.SourceTitle, h => h.ResearcherId).Should().Equal(new Dictionary<string, int> { { "W1", 1 }, { "W2", 2 } });
            Db.All<Blocklist>().ToDictionary(h => h.SourceTitle, h => h.ResearcherId).Should().Equal(new Dictionary<string, int> { { "W1", 1 }, { "W2", 2 } });
        }

        [Test]
        public void the_work_should_get_its_new_home_and_authors_and_keep_its_citekey()
        {
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkAuthorRepository>(Mocker.Resolve<WorkAuthorRepository>());
            _shared.WorkAuthors = new List<WorkAuthor> { new WorkAuthor { Position = 1, Name = "Bassam Jamil Mohd", ForeignResearcherId = "A2" } };

            Mocker.Resolve<WorkService>().SetResearcher(new List<Work> { _shared }, _event.To);

            var stored = Db.All<Work>().Single(b => b.Id == _shared.Id);
            stored.ResearcherMetadataId.Should().Be(20);
            stored.Citekey.Should().Be("w2");
            Db.All<Work>().Single(b => b.Id == _own.Id).ResearcherMetadataId.Should().Be(10);
            Db.All<WorkAuthor>().Single().Name.Should().Be("Bassam Jamil Mohd");
        }
    }
}
