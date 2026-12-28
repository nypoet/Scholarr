using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Configuration;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.Arxiv;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Qualities;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.OpenAlex
{
    // Adds a researcher through the real add and refresh services and a real database, with
    // OpenAlex answered from the recorded responses in Files/Metadata/openalex
    [TestFixture]
    public class OpenAlexAddResearcherFixture : DbTest
    {
        private const string CoAuthorUrl = "https://openalex.org/A999";

        private ResearcherService _researcherService;
        private WorkService _workService;
        private AddResearcherService _addResearcherService;
        private RefreshResearcherService _refreshResearcherService;
        private AuthorResource _tao;
        private List<WorkResource> _works;

        [SetUp]
        public void SetUp()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "openalex");
            _tao = OpenAlexProxy.Deserialize<AuthorResource>(File.ReadAllText(Path.Combine(dir, "author-tao.json")));
            _works = OpenAlexProxy.Deserialize<ListResource<WorkResource>>(File.ReadAllText(Path.Combine(dir, "works-tao.json"))).Results;

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-key");
            GivenResearcher(_tao, _works);

            Mocker.SetConstant<IResearcherRepository>(Mocker.Resolve<ResearcherRepository>());
            Mocker.SetConstant<IResearcherMetadataRepository>(Mocker.Resolve<ResearcherMetadataRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkAuthorRepository>(Mocker.Resolve<WorkAuthorRepository>());
            Mocker.SetConstant<ICitekeyService>(Mocker.Resolve<CitekeyService>());
            Mocker.SetConstant<IWorkVersionRepository>(Mocker.Resolve<WorkVersionRepository>());
            Mocker.SetConstant<IImportListExclusionRepository>(Mocker.Resolve<ImportListExclusionRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IProviderRecordRepository>(Mocker.Resolve<ProviderRecordRepository>());
            Mocker.SetConstant<IMetadataMergeService>(Mocker.Resolve<MetadataMergeService>());

            // The metadata profile keeps every work
            Mocker.GetMock<IMetadataProfileService>().Setup(x => x.Exists(It.IsAny<int>())).Returns(true);
            Mocker.GetMock<IMetadataProfileService>()
                .Setup(x => x.FilterWorks(It.IsAny<Researcher>(), It.IsAny<int>()))
                .Returns((Researcher a, int id) => a.Works.Value);
            Mocker.GetMock<IRootFolderService>().Setup(x => x.All()).Returns(new List<RootFolder>());
            Mocker.GetMock<IAddResearcherValidator>().Setup(x => x.Validate(It.IsAny<Researcher>())).Returns(new ValidationResult());

            Mocker.SetConstant<IResearcherMetadataService>(Mocker.Resolve<ResearcherMetadataService>());
            _researcherService = Mocker.Resolve<ResearcherService>();
            Mocker.SetConstant<IResearcherService>(_researcherService);
            _workService = Mocker.Resolve<WorkService>();
            Mocker.SetConstant<IWorkService>(_workService);
            Mocker.SetConstant<IWorkVersionService>(Mocker.Resolve<WorkVersionService>());
            Mocker.SetConstant<IImportListExclusionService>(Mocker.Resolve<ImportListExclusionService>());
            Mocker.SetConstant<IMediaFileService>(Mocker.Resolve<MediaFileService>());
            Mocker.SetConstant<IRefreshWorkVersionService>(Mocker.Resolve<RefreshWorkVersionService>());

            var provider = Mocker.Resolve<OpenAlexProvider>();
            Mocker.SetConstant<IProvideResearcherInfo>(provider);
            Mocker.SetConstant<IProvideWorkInfo>(provider);

            _addResearcherService = Mocker.Resolve<AddResearcherService>();
            Mocker.SetConstant<IRefreshWorkService>(Mocker.Resolve<RefreshWorkService>());
            Mocker.SetConstant<IHandOverSharedWorks>(Mocker.Resolve<HandOverSharedWorksService>());
            _refreshResearcherService = Mocker.Resolve<RefreshResearcherService>();
        }

        private void GivenResearcher(AuthorResource author, List<WorkResource> works)
        {
            var id = OpenAlexProxy.ShortId(author.Id);

            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetResearcher(id)).Returns(author);
            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.GetWorksByResearcher(author.Id, "*", It.IsAny<int>()))
                .Returns(new ListResource<WorkResource> { Meta = new ListMetaResource(), Results = works });
        }

        private Researcher AddAndRefresh(string foreignResearcherId)
        {
            var added = _addResearcherService.AddResearcher(new Researcher
            {
                Metadata = new ResearcherMetadata { ForeignResearcherId = foreignResearcherId },
                Path = Path.Combine(TempFolder, foreignResearcherId),
                MetadataProfileId = 1,
                Monitored = true
            });

            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = added.Id, Trigger = CommandTrigger.Manual });

            return _researcherService.FindById(foreignResearcherId);
        }

        [Test]
        public void should_add_researcher_with_their_works()
        {
            var researcher = AddAndRefresh("A5066728260");

            researcher.Name.Should().Be("Terence Tao");
            researcher.Metadata.Value.Links.Should().Contain(l => l.Name == "ORCID");

            var works = _workService.GetWorksByResearcher(researcher.Id);
            works.Select(b => b.ForeignWorkId).Should().BeEquivalentTo(_works.Select(w => OpenAlexProxy.ShortId(w.Id)));
            works.Should().OnlyContain(b => b.ResearcherMetadataId == researcher.ResearcherMetadataId);
            works.Should().OnlyContain(b => b.Citekey != null);
            works.Select(b => b.Citekey).Should().OnlyHaveUniqueItems();

            // One Version per copy (#62), exactly one of them monitored
            var versions = Mocker.Resolve<IWorkVersionService>().GetWorkVersionsByWork(works.Select(b => b.Id).ToList());
            versions.Should().HaveCount(_works.Sum(w => OpenAlexMapper.MapWork(w).Versions.Value.Count)).And.HaveCountGreaterThan(works.Count);
            versions.GroupBy(v => v.WorkId).Should().OnlyContain(g => g.Count(v => v.Monitored) == 1);
        }

        // #106
        [Test]
        public void refresh_should_add_no_works_when_only_added_ones_are_listed()
        {
            var tao = AddAndRefresh("A5066728260");
            var works = _workService.GetWorksByResearcher(tao.Id);
            var kept = works.First();
            _workService.DeleteMany(works.Skip(1).ToList());

            var title = kept.Title;
            kept.Title = "An old title";
            _workService.UpdateWork(kept);

            RefreshListing(tao.Id, ListWorksTypes.Added);
            _workService.GetWorksByResearcher(tao.Id).Should().ContainSingle().Which.Title.Should().Be(title);

            RefreshListing(tao.Id, ListWorksTypes.All);
            _workService.GetWorksByResearcher(tao.Id).Should().HaveCount(works.Count);

            RefreshListing(tao.Id, ListWorksTypes.Added);
            _workService.GetWorksByResearcher(tao.Id).Should().HaveCount(works.Count);
        }

        private void RefreshListing(int researcherId, ListWorksTypes listWorks)
        {
            var researcher = _researcherService.GetResearcher(researcherId);
            researcher.ListWorks = listWorks;
            _researcherService.UpdateResearcher(researcher);

            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = researcherId, Trigger = CommandTrigger.Manual });
            _researcherService.GetResearcher(researcherId).ListWorks.Should().Be(listWorks);
        }

        // Before #62 every work had one Version keyed by the work ID; the next refresh replaces it
        // with one per copy and moves its files to the copy with the same landing page
        [Test]
        public void refresh_should_replace_the_old_single_version_and_keep_its_files()
        {
            var record = _works.First(w => (w.Locations?.Count ?? 0) > 1 && w.PrimaryLocation?.LandingPageUrl != null);
            var tao = AddAndRefresh("A5066728260");
            var work = _workService.FindById(OpenAlexProxy.ShortId(record.Id));
            var workVersions = Mocker.Resolve<IWorkVersionService>();
            var mediaFiles = Mocker.Resolve<IMediaFileService>();

            var primary = workVersions.GetWorkVersionsByWork(work.Id).Single(e => e.Monitored);
            var others = workVersions.GetWorkVersionsByWork(work.Id).Where(e => e.Id != primary.Id).ToList();
            workVersions.DeleteMany(others);
            primary.ForeignVersionId = work.ForeignWorkId;
            primary.TitleSlug = work.ForeignWorkId;
            workVersions.UpdateMany(new List<WorkVersion> { primary });

            var file = Builder<WorkFile>.CreateNew()
                .With(f => f.Id = 0)
                .With(f => f.VersionId = primary.Id)
                .With(f => f.Path = Path.Combine(TempFolder, "paper.pdf"))
                .With(f => f.Quality = new QualityModel(Quality.PDF))
                .Build();
            mediaFiles.Add(file);

            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = tao.Id, Trigger = CommandTrigger.Manual });

            var versions = workVersions.GetWorkVersionsByWork(work.Id);
            versions.Should().NotContain(v => v.ForeignVersionId == work.ForeignWorkId);
            versions.Should().HaveCount(OpenAlexMapper.MapWork(record).Versions.Value.Count);

            var moved = mediaFiles.GetFilesByWorkVersion(versions.Single(v => v.Links.Any(l => l.Url == record.PrimaryLocation.LandingPageUrl)).Id);
            moved.Should().ContainSingle().Which.Id.Should().Be(file.Id);
        }

        [Test]
        public void named_researcher_should_be_saved_at_once_and_filled_in_by_the_refresh()
        {
            var added = _addResearcherService.AddResearcher(new Researcher
            {
                Metadata = new ResearcherMetadata { ForeignResearcherId = "A5066728260", Name = "Terence Tao" },
                Path = Path.Combine(TempFolder, "named"),
                MetadataProfileId = 1,
                Monitored = true
            });

            // Saved without asking OpenAlex, and nothing to show yet
            Mocker.GetMock<IOpenAlexProxy>().VerifyNoOtherCalls();
            _researcherService.FindById("A5066728260").Should().NotBeNull();
            _workService.GetWorksByResearcher(added.Id).Should().BeEmpty();

            // The refresh queued after adding fills in the details and works
            _refreshResearcherService.Execute(new RefreshResearcherCommand(added.Id, true));

            _researcherService.FindById("A5066728260").Metadata.Value.Links.Should().Contain(l => l.Name == "ORCID");
            _workService.GetWorksByResearcher(added.Id).Should().HaveCount(_works.Count);
        }

        [Test]
        public void work_from_a_search_should_be_saved_at_once_and_filled_in_by_the_refresh()
        {
            var record = _works.First(w => w.PublicationDate != null);

            // What the search box sends back: the work's title and version, under the researcher
            var work = new Work
            {
                ForeignWorkId = OpenAlexProxy.ShortId(record.Id),
                Title = record.Title,
                Monitored = true,
                Versions = OpenAlexMapper.MapWork(record).Versions.Value,
                AddOptions = new AddWorkOptions(),
                Researcher = new Researcher
                {
                    Metadata = new ResearcherMetadata { ForeignResearcherId = "A5066728260", Name = "Terence Tao" },
                    Path = Path.Combine(TempFolder, "work"),
                    MetadataProfileId = 1,
                    Monitored = true
                }
            };
            work.ResearcherMetadata = work.Researcher.Value.Metadata.Value;

            Mocker.SetConstant<IAddResearcherService>(_addResearcherService);
            Mocker.Resolve<AddWorkService>().AddWork(work);

            // Saved without asking OpenAlex, with the researcher and no publication date yet
            Mocker.GetMock<IOpenAlexProxy>().VerifyNoOtherCalls();
            var researcher = _researcherService.FindById("A5066728260");
            var saved = _workService.FindById(work.ForeignWorkId);
            saved.ResearcherMetadataId.Should().Be(researcher.ResearcherMetadataId);
            saved.ReleaseDate.Should().BeNull();

            // The refresh queued after adding fills in the work and the researcher
            _refreshResearcherService.Execute(new RefreshResearcherCommand(researcher.Id));

            _workService.FindById(work.ForeignWorkId).ReleaseDate.Should().NotBeNull();
            _researcherService.FindById("A5066728260").Metadata.Value.Links.Should().Contain(l => l.Name == "ORCID");
        }

        [Test]
        public void saved_answer_should_fill_gaps_on_every_refresh()
        {
            var record = _works.First(w => w.Doi != null);
            record.AbstractInvertedIndex = null;
            record.Biblio = null;

            Mocker.Resolve<IProviderRecordRepository>().Insert(new ProviderRecord
            {
                Provider = MetadataMerger.Crossref,
                Identifier = OpenAlexProxy.BareDoi(record.Doi),
                Found = true,
                Checked = System.DateTime.UtcNow,
                Overview = "Filled in from a saved answer.",
                PageCount = 7
            });

            WorkVersion WorkVersion() => Mocker.Resolve<IWorkVersionService>().GetWorkVersionsByWork(_workService.FindById(OpenAlexProxy.ShortId(record.Id)).Id).Single(e => e.Monitored);

            var tao = AddAndRefresh("A5066728260");

            WorkVersion().Overview.Should().Be("Filled in from a saved answer.");
            WorkVersion().PageCount.Should().Be(7);

            // The next refresh brings OpenAlex's gaps again; the saved answer is applied again
            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = tao.Id, Trigger = CommandTrigger.Manual });

            WorkVersion().Overview.Should().Be("Filled in from a saved answer.");
            WorkVersion().PageCount.Should().Be(7);
            _workService.FindById(OpenAlexProxy.ShortId(record.Id)).MetadataSources.Should()
                .Contain("overview", "Crossref").And.Contain("pageCount", "Crossref");
        }

        [Test]
        public void arxiv_should_fill_a_missing_abstract_that_stays_after_the_next_refresh()
        {
            var record = _works.Single(w => w.Ids?.Arxiv == "https://arxiv.org/abs/math/0409186");
            record.AbstractInvertedIndex = null;

            Mocker.GetMock<IArxivProxy>()
                .Setup(p => p.GetEntries(It.IsAny<IEnumerable<string>>()))
                .Returns((IEnumerable<string> ids) => ids.Where(id => id == "math/0409186")
                    .Select(id => new ArxivEntry { Id = id, Version = 2, Summary = "The abstract from arXiv.", Comment = "39 pages" }).ToList());

            var tao = AddAndRefresh("A5066728260");
            var fillIn = Mocker.Resolve<ArxivFillInService>();
            WorkVersion WorkVersion() => Mocker.Resolve<IWorkVersionService>().GetWorkVersionsByWork(_workService.FindById(OpenAlexProxy.ShortId(record.Id)).Id).Single(e => e.Monitored);

            WorkVersion().Overview.Should().BeEmpty();
            fillIn.Execute(new FillInFromArxivCommand(tao.Id));
            WorkVersion().Overview.Should().Be("The abstract from arXiv.");

            // The next refresh brings OpenAlex's empty abstract again; the saved answer is applied
            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = tao.Id, Trigger = CommandTrigger.Manual });
            fillIn.Execute(new FillInFromArxivCommand(tao.Id));

            WorkVersion().Overview.Should().Be("The abstract from arXiv.");
            WorkVersion().Disambiguation.Should().Be("39 pages");

            // #62: the arXiv copy keeps the version arXiv reported through OpenAlex refreshes
            var arxivCopy = Mocker.Resolve<IWorkVersionService>().GetWorkVersionByForeignWorkVersionId(OpenAlexMapper.ArxivKey(OpenAlexProxy.ShortId(record.Id), "math/0409186"));
            arxivCopy.ArxivVersion.Should().Be(2);
            arxivCopy.PdfUrl.Should().Be("https://arxiv.org/pdf/math/0409186v2");
            _workService.FindById(OpenAlexProxy.ShortId(record.Id)).MetadataSources.Should().Contain("overview", "arXiv");
            Mocker.GetMock<IArxivProxy>().Verify(p => p.GetEntries(It.IsAny<IEnumerable<string>>()), Times.Once());
        }

        [Test]
        public void shared_work_should_stay_with_the_researcher_who_has_it()
        {
            var shared = _works.First();
            var coAuthor = new AuthorResource { Id = CoAuthorUrl, DisplayName = "Co Author" };
            GivenResearcher(coAuthor, new List<WorkResource> { shared });

            var tao = AddAndRefresh("A5066728260");
            var other = AddAndRefresh("A999");

            // Refresh both again: the shared work must not move back and forth or be added twice
            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = tao.Id, Trigger = CommandTrigger.Manual });
            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = other.Id, Trigger = CommandTrigger.Manual });

            _workService.FindById(OpenAlexProxy.ShortId(shared.Id)).ResearcherMetadataId.Should().Be(tao.ResearcherMetadataId);
            _workService.GetWorksByResearcher(other.Id).Should().BeEmpty();
            _workService.GetWorksByResearcher(tao.Id).Should().HaveCount(_works.Count);
        }

        [Test]
        public void shared_work_should_stay_with_the_home_the_user_chose()
        {
            var shared = _works.First();
            shared.Authorships.Add(new AuthorshipResource { Author = new AuthorRefResource { Id = CoAuthorUrl, DisplayName = "Co Author" } });
            GivenResearcher(new AuthorResource { Id = CoAuthorUrl, DisplayName = "Co Author" }, new List<WorkResource> { shared });

            var tao = AddAndRefresh("A5066728260");
            var other = AddAndRefresh("A999");
            var record = _workService.FindById(OpenAlexProxy.ShortId(shared.Id));

            Mocker.Resolve<HandOverSharedWorksService>().MoveTo(record.Id, other.Id);

            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = tao.Id, Trigger = CommandTrigger.Manual });
            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = other.Id, Trigger = CommandTrigger.Manual });

            var after = _workService.FindById(OpenAlexProxy.ShortId(shared.Id));
            after.Id.Should().Be(record.Id);
            after.Citekey.Should().Be(record.Citekey);
            after.ResearcherMetadataId.Should().Be(other.ResearcherMetadataId);
            _workService.GetLinkedWorks(tao.Id).Should().HaveCount(_works.Count);
        }

        [Test]
        public void shared_work_should_go_to_the_co_author_when_its_home_is_no_longer_credited()
        {
            var shared = _works.First();
            var coAuthor = new AuthorResource { Id = CoAuthorUrl, DisplayName = "Co Author" };
            shared.Authorships.Add(new AuthorshipResource { Author = new AuthorRefResource { Id = CoAuthorUrl, DisplayName = "Co Author" } });
            GivenResearcher(coAuthor, new List<WorkResource> { shared });

            var tao = AddAndRefresh("A5066728260");
            var other = AddAndRefresh("A999");

            shared.Authorships.RemoveAll(a => a.Author?.Id == _tao.Id);
            GivenResearcher(_tao, _works.Skip(1).ToList());
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetWork(OpenAlexProxy.ShortId(shared.Id))).Returns(shared);

            _refreshResearcherService.Execute(new RefreshResearcherCommand { ResearcherId = tao.Id, Trigger = CommandTrigger.Manual });

            _workService.FindById(OpenAlexProxy.ShortId(shared.Id)).ResearcherMetadataId.Should().Be(other.ResearcherMetadataId);
            _workService.GetLinkedWorks(tao.Id).Should().HaveCount(_works.Count - 1);
        }
    }
}
