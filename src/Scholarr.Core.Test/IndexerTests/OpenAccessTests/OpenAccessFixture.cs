using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Download.Clients.Direct;
using Scholarr.Core.Indexers;
using Scholarr.Core.Indexers.OpenAccess;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.IndexerTests.OpenAccessTests
{
    // #64: open copies Scholarr knows about, offered as Direct releases
    [TestFixture]
    public class OpenAccessFixture : CoreTest<OpenAccess>
    {
        private Researcher _researcher;
        private Work _work;
        private Work _preprint;
        private List<WorkVersion> _copies;

        [SetUp]
        public void Setup()
        {
            _researcher = new Researcher { Id = 3, Name = "Thaier S. Hayajneh", ResearcherMetadataId = 30 };

            _work = new Work
            {
                Id = 805,
                ResearcherMetadataId = 30,
                ForeignWorkId = "W2805383889",
                Title = "Healthcare Blockchain System Using Smart Contracts",
                AnyVersionOk = true,
                ReleaseDate = new DateTime(2018, 6, 6)
            };

            _preprint = new Work
            {
                Id = 900,
                ResearcherMetadataId = 30,
                ForeignWorkId = "W7000000001",
                Title = "Securing Smart Contracts",
                ArxivId = "2511.02864",
                AnyVersionOk = true,
                ReleaseDate = new DateTime(2025, 11, 4)
            };

            _copies = new List<WorkVersion>
            {
                Copy(1, 805, "W2805383889:S1", VersionType.Published, "https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf"),
                Copy(2, 805, "W2805383889:S2", VersionType.Accepted, "https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1"),
                Copy(3, 805, "W2805383889:S3", VersionType.Published, null),
                Copy(4, 805, "W2805383889:S4", VersionType.Published, "https://example.org/closed.pdf", open: false),
                Copy(5, 805, "W2805383889:S5", VersionType.Unknown, "https://repository.example.edu/paper.pdf"),
                Copy(6, 900, "W7000000001:arxiv:2511.02864", VersionType.Preprint, "https://arxiv.org/pdf/2511.02864v3", arxivVersion: 3)
            };

            Subject.Definition = new IndexerDefinition { Id = 7, Name = "Open Access", Priority = 25 };

            Mocker.GetMock<IWorkVersionService>()
                .Setup(s => s.GetWorkVersionsByWork(It.IsAny<IEnumerable<int>>()))
                .Returns<IEnumerable<int>>(ids => _copies.Where(c => ids.Contains(c.WorkId)).ToList());

            Mocker.GetMock<IResearcherService>()
                .Setup(s => s.GetResearcherByMetadataId(30))
                .Returns(_researcher);
        }

        private static WorkVersion Copy(int id, int workId, string key, VersionType type, string pdfUrl, bool open = true, int? arxivVersion = null)
        {
            return new WorkVersion
            {
                Id = id,
                WorkId = workId,
                ForeignVersionId = key,
                VersionType = type,
                PdfUrl = pdfUrl,
                IsOpenAccess = open,
                ArxivVersion = arxivVersion,
                Links = new List<Links> { new Links { Url = "https://doi.org/10.1007/s10916-018-0982-x" } }
            };
        }

        private static PagingSpec<Work> WithRecords(PagingSpec<Work> spec, List<Work> records)
        {
            spec.Records = records;
            return spec;
        }

        private IList<ReleaseInfo> Search(params Work[] works)
        {
            return Subject.Fetch(new WorkSearchCriteria { Researcher = _researcher, Works = works.ToList() }).GetAwaiter().GetResult();
        }

        [Test]
        public void should_offer_only_open_copies_with_a_pdf_link()
        {
            Search(_work).Select(r => r.DownloadUrl).Should().BeEquivalentTo(
                "https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf",
                "https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1",
                "https://repository.example.edu/paper.pdf");
        }

        // #64: Edit work → Version pins one copy
        [Test]
        public void a_pinned_work_should_be_offered_only_its_pinned_copy()
        {
            _work.AnyVersionOk = false;
            _copies.Single(c => c.Id == 2).Monitored = true;

            Search(_work).Select(r => r.DownloadUrl).Should().Equal("https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1");
        }

        [Test]
        public void a_work_pinned_to_a_copy_with_no_open_pdf_should_be_offered_nothing()
        {
            _work.AnyVersionOk = false;
            _copies.Single(c => c.Id == 4).Monitored = true;

            Search(_work).Should().BeEmpty();
        }

        [Test]
        public void releases_should_be_direct_and_name_their_work()
        {
            var release = Search(_work).OfType<DirectReleaseInfo>().First();

            release.DownloadProtocol.Should().Be(DownloadProtocol.Direct);
            release.IndexerId.Should().Be(7);
            release.Indexer.Should().Be("Open Access");
            release.ForeignWorkId.Should().Be("W2805383889");
            release.Researcher.Should().Be("Thaier S. Hayajneh");
            release.Work.Should().Be(_work.Title);
            release.InfoUrl.Should().Be("https://doi.org/10.1007/s10916-018-0982-x");
            release.PublishDate.Should().Be(new DateTime(2018, 6, 6));
            release.Title.Should().Be("Thaier S. Hayajneh - Healthcare Blockchain System Using Smart Contracts (2018) [Published Version, link.springer.com] PDF");
        }

        [Test]
        public void each_copy_should_get_the_quality_of_its_version()
        {
            var qualities = Search(_work, _preprint)
                .Cast<DirectReleaseInfo>()
                .ToDictionary(r => r.DownloadUrl, r => r.ToParsedWorkInfo().Quality);

            qualities["https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf"].Quality.Should().Be(Quality.PublishedPDF);
            qualities["https://research.library.fordham.edu/cgi/viewcontent.cgi?article=1"].Quality.Should().Be(Quality.AcceptedPDF);
            qualities["https://repository.example.edu/paper.pdf"].Quality.Should().Be(Quality.PDF);
            qualities["https://arxiv.org/pdf/2511.02864v3"].Quality.Should().Be(Quality.PreprintPDF);
            qualities["https://arxiv.org/pdf/2511.02864v3"].Revision.Version.Should().Be(3);
        }

        [Test]
        public void copies_of_the_same_version_on_different_hosts_should_have_different_titles()
        {
            _copies.Add(Copy(7, 805, "W2805383889:S7", VersionType.Published, "https://europepmc.org/articles/pmc1/pdf"));

            Search(_work).Where(r => r.Title.Contains("Published Version")).Select(r => r.Title).Should().OnlyHaveUniqueItems().And.HaveCount(2);
        }

        [Test]
        public void old_style_arxiv_ids_should_still_give_the_version()
        {
            _preprint.ArxivId = "math/0409186";
            _copies.Single(c => c.Id == 6).ArxivVersion = 2;

            var release = Search(_preprint).Cast<DirectReleaseInfo>().Single();

            release.Title.Should().Contain("arXiv math_0409186v2");
            release.ToParsedWorkInfo().Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void rss_should_offer_wanted_works_newest_first_and_at_most_the_limit()
        {
            var works = Enumerable.Range(1, 80).Select(i => new Work
            {
                Id = 1000 + i,
                ResearcherMetadataId = 30,
                ForeignWorkId = "W" + i,
                Title = "Paper " + i,
                AnyVersionOk = true,
                ReleaseDate = new DateTime(2000, 1, 1).AddDays(i)
            }).ToList();

            foreach (var work in works)
            {
                _copies.Add(Copy(1000 + work.Id, work.Id, work.ForeignWorkId + ":S1", VersionType.Published, $"https://example.org/{work.Id}.pdf"));
                _copies.Add(Copy(2000 + work.Id, work.Id, work.ForeignWorkId + ":S2", VersionType.Accepted, $"https://repo.example.edu/{work.Id}.pdf"));
            }

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>()))
                .Returns<PagingSpec<Work>>(spec => WithRecords(spec, works.Take(50).ToList()));

            Mocker.GetMock<IWorkCutoffService>()
                .Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>()))
                .Returns<PagingSpec<Work>>(spec => WithRecords(spec, works.Skip(40).ToList()));

            var releases = Subject.FetchRecent().GetAwaiter().GetResult();

            releases.Should().HaveCount(OpenAccess.RssLimit);
            releases.Cast<DirectReleaseInfo>().First().ForeignWorkId.Should().Be("W80");
            releases.Select(r => r.Guid).Should().OnlyHaveUniqueItems();
            releases.Should().OnlyContain(r => r.Researcher == "Thaier S. Hayajneh");
        }

        [Test]
        public void rss_should_ask_only_for_monitored_works_of_monitored_researchers()
        {
            PagingSpec<Work> asked = null;

            Mocker.GetMock<IWorkService>()
                .Setup(s => s.WorksWithoutFiles(It.IsAny<PagingSpec<Work>>()))
                .Callback<PagingSpec<Work>>(spec => asked = spec)
                .Returns<PagingSpec<Work>>(spec => WithRecords(spec, new List<Work>()));
            Mocker.GetMock<IWorkCutoffService>()
                .Setup(s => s.WorksWhereCutoffUnmet(It.IsAny<PagingSpec<Work>>()))
                .Returns<PagingSpec<Work>>(spec => WithRecords(spec, new List<Work>()));

            Subject.FetchRecent().GetAwaiter().GetResult().Should().BeEmpty();

            asked.FilterClauses.Should().Equal(WorkAuthorRepository.WantedSql);
            asked.SortKey.Should().Be("releaseDate");
            asked.SortDirection.Should().Be(SortDirection.Descending);
        }

        // #84: Wiley works with no open published copy, through the user's Wiley token
        private Work GivenWileyWork(params WorkVersion[] extra)
        {
            Mocker.GetMock<IWileyTdm>().SetupGet(w => w.OffersClosedAccess).Returns(true);

            var work = new Work
            {
                Id = 827,
                ResearcherMetadataId = 30,
                ForeignWorkId = "W2303355851",
                Title = "Modeling and optimization of the lightweight HIGHT block cipher design",
                Doi = "10.1002/sec.1479",
                AnyVersionOk = true,
                ReleaseDate = new DateTime(2016, 3, 1)
            };

            _copies.Add(Copy(10, 827, "W2303355851:S120683614", VersionType.Published, null, open: false));
            _copies.AddRange(extra);

            return work;
        }

        [Test]
        public void should_offer_wiley_for_a_wiley_work_with_no_open_copy()
        {
            var release = Search(GivenWileyWork()).Cast<DirectReleaseInfo>().Single();

            release.DownloadUrl.Should().Be("https://api.wiley.com/onlinelibrary/tdm/v1/articles/10.1002%2Fsec.1479");
            release.Title.Should().Be("Thaier S. Hayajneh - Modeling and optimization of the lightweight HIGHT block cipher design (2016) [Published Version, Wiley TDM, needs access] PDF");
            release.Source.Should().Be("api.wiley.com");
            release.ToParsedWorkInfo().Quality.Quality.Should().Be(Quality.PublishedPDF);
        }

        [Test]
        public void should_offer_wiley_as_an_upgrade_from_an_open_preprint()
        {
            var work = GivenWileyWork(Copy(11, 827, "W2303355851:arxiv:1601.00001", VersionType.Preprint, "https://arxiv.org/pdf/1601.00001v1"));

            Search(work).Select(r => r.DownloadUrl).Should().BeEquivalentTo(
                "https://arxiv.org/pdf/1601.00001v1",
                "https://api.wiley.com/onlinelibrary/tdm/v1/articles/10.1002%2Fsec.1479");
        }

        [Test]
        public void should_not_offer_wiley_when_an_open_published_copy_can_be_downloaded()
        {
            var work = GivenWileyWork(Copy(11, 827, "W2303355851:S1", VersionType.Published, "https://onlinelibrary.wiley.com/doi/pdfdirect/10.1002/sec.1479"));

            Search(work).Select(r => r.DownloadUrl).Should().Equal("https://onlinelibrary.wiley.com/doi/pdfdirect/10.1002/sec.1479");
        }

        [Test]
        public void should_not_offer_wiley_with_the_switch_off()
        {
            var work = GivenWileyWork();
            Mocker.GetMock<IWileyTdm>().SetupGet(w => w.OffersClosedAccess).Returns(false);

            Search(work).Should().BeEmpty();
        }

        [Test]
        public void should_not_offer_wiley_for_other_publishers_works()
        {
            var work = GivenWileyWork();
            work.Doi = "10.1007/s10916-018-0982-x";

            Search(work).Should().BeEmpty();
        }

        [Test]
        public void a_work_pinned_to_another_copy_should_not_be_offered_wiley()
        {
            var work = GivenWileyWork(Copy(11, 827, "W2303355851:arxiv:1601.00001", VersionType.Preprint, "https://arxiv.org/pdf/1601.00001v1"));
            work.AnyVersionOk = false;
            _copies.Single(c => c.Id == 11).Monitored = true;

            Search(work).Select(r => r.DownloadUrl).Should().Equal("https://arxiv.org/pdf/1601.00001v1");
        }
    }
}
