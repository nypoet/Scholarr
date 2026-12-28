using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Configuration;
using Scholarr.Core.History;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Qualities;
using Scholarr.Core.Queue;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.OpenAlex
{
    // #100, from OpenAlex's answer to the database: W1 is the preprint and W2 the published paper
    [TestFixture]
    public class MergePreprintsFixture : DbTest<MergePreprintsService, WorkMerge>
    {
        private const string Title = "Some remarks on the lonely runner conjecture";

        private AuthorResource _tao;
        private List<WorkResource> _records;
        private Researcher _researcher;
        private IWorkService _works;
        private IWorkVersionService _copies;
        private IMediaFileService _files;
        private IHistoryService _history;
        private RefreshResearcherService _refresh;

        [SetUp]
        public void SetUp()
        {
            _tao = new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "Terence Tao" };
            _records = new List<WorkResource>
            {
                Work("W1", 2017, Copy("submittedVersion", "https://arxiv.org/abs/1701.02048", "https://openalex.org/S1")),
                Work("W2", 2018, Copy("publishedVersion", "https://doi.org/10.55016/x", "https://openalex.org/S2")),
                Work("W3", 2019, Copy("publishedVersion", "https://doi.org/10.1/y", "https://openalex.org/S2"))
            };
            _records[0].Ids = new WorkIdsResource { Arxiv = "https://arxiv.org/abs/1701.02048" };
            _records[2].Title = "Another paper altogether";

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-key");
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetResearcher("A1")).Returns(_tao);
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetWork(It.IsAny<string>()))
                .Returns<string>(id => _records.SingleOrDefault(w => w.Id.EndsWith("/" + id)));
            GivenListed("W1", "W2", "W3");

            Mocker.GetMock<IMetadataProfileService>().Setup(x => x.FilterWorks(It.IsAny<Researcher>(), It.IsAny<int>())).Returns((Researcher a, int id) => a.Works.Value);
            Mocker.GetMock<IRootFolderService>().Setup(x => x.All()).Returns(new List<RootFolder>());
            Mocker.GetMock<IConfigService>().SetupGet(c => c.RecycleBin).Returns(string.Empty);
            Mocker.GetMock<IQueueService>().Setup(q => q.GetQueue()).Returns(new List<Core.Queue.Queue>());

            Mocker.SetConstant<IResearcherRepository>(Mocker.Resolve<ResearcherRepository>());
            Mocker.SetConstant<IResearcherMetadataRepository>(Mocker.Resolve<ResearcherMetadataRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkAuthorRepository>(Mocker.Resolve<WorkAuthorRepository>());
            Mocker.SetConstant<ICitekeyService>(Mocker.Resolve<CitekeyService>());
            Mocker.SetConstant<IWorkVersionRepository>(Mocker.Resolve<WorkVersionRepository>());
            Mocker.SetConstant<IImportListExclusionRepository>(Mocker.Resolve<ImportListExclusionRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());
            Mocker.SetConstant<IWorkMergeRepository>(Mocker.Resolve<WorkMergeRepository>());
            Mocker.SetConstant<IResearcherMetadataService>(Mocker.Resolve<ResearcherMetadataService>());
            Mocker.SetConstant<IResearcherService>(Mocker.Resolve<ResearcherService>());
            _copies = Mocker.Resolve<WorkVersionService>();
            Mocker.SetConstant(_copies);
            _works = Mocker.Resolve<WorkService>();
            Mocker.SetConstant(_works);
            _files = Mocker.Resolve<MediaFileService>();
            Mocker.SetConstant(_files);
            _history = Mocker.Resolve<HistoryService>();
            Mocker.SetConstant(_history);
            Mocker.SetConstant<IImportListExclusionService>(Mocker.Resolve<ImportListExclusionService>());
            Mocker.SetConstant<IRefreshWorkVersionService>(Mocker.Resolve<RefreshWorkVersionService>());
            Mocker.SetConstant<IMergedWorks>(Mocker.Resolve<MergedWorksService>());

            var provider = Mocker.Resolve<OpenAlexProvider>();
            Mocker.SetConstant<IProvideResearcherInfo>(provider);
            Mocker.SetConstant<IProvideWorkInfo>(provider);
            Mocker.SetConstant<ISearchForNewWork>(provider);
            Mocker.SetConstant<IRefreshWorkService>(Mocker.Resolve<RefreshWorkService>());
            Mocker.SetConstant<IHandOverSharedWorks>(Mocker.Resolve<HandOverSharedWorksService>());
            _refresh = Mocker.Resolve<RefreshResearcherService>();

            _researcher = new Researcher { Metadata = OpenAlexMapper.MapResearcherMetadata(_tao), CleanName = "terencetao", Path = Path.Combine(TempFolder, "tao"), MetadataProfileId = 1, Monitored = true };
            Mocker.Resolve<IResearcherMetadataService>().Upsert(_researcher.Metadata.Value);
            _researcher.ResearcherMetadataId = _researcher.Metadata.Value.Id;
            Mocker.Resolve<IResearcherRepository>().Insert(_researcher);
            Refresh();
        }

        private static WorkResource Work(string id, int year, LocationResource copy)
        {
            return new WorkResource
            {
                Id = "https://openalex.org/" + id,
                Title = Title,
                PublicationYear = year,
                Authorships = new List<AuthorshipResource> { new () { Author = new AuthorRefResource { Id = "https://openalex.org/A1", DisplayName = "Terence C. Tao" } } },
                PrimaryLocation = copy,
                Locations = new List<LocationResource> { copy }
            };
        }

        private static LocationResource Copy(string version, string url, string source)
        {
            return new LocationResource { IsOa = true, Version = version, LandingPageUrl = url, PdfUrl = url + ".pdf", Source = new SourceResource { Id = source } };
        }

        private void GivenListed(params string[] ids)
        {
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetWorksByResearcher(_tao.Id, "*", It.IsAny<int>()))
                .Returns(() => new ListResource<WorkResource> { Meta = new ListMetaResource(), Results = _records.Where(w => ids.Contains(OpenAlexProxy.ShortId(w.Id))).ToList() });
        }

        private WorkFile GivenFile(string workId, Quality quality)
        {
            var copy = _copies.GetWorkVersionsByWork(_works.FindById(workId).Id).First();

            return _files.Add(new WorkFile { VersionId = copy.Id, Path = Path.Combine(TempFolder, "tao", workId + ".pdf"), Quality = new QualityModel(quality) });
        }

        private void Refresh() => _refresh.Execute(new RefreshResearcherCommand { ResearcherId = _researcher.Id, Trigger = CommandTrigger.Manual });

        private void Merge()
        {
            Subject.Execute(new MergePreprintsCommand());

            // The event is mocked, so do what EditionService does when a work is deleted
            _copies.DeleteMany(Mocker.Resolve<IWorkVersionRepository>().All().Where(e => _works.GetAllWorks().All(b => b.Id != e.WorkId)).ToList());
        }

        private List<string> Library() => _works.GetAllWorks().Select(b => b.ForeignWorkId).OrderBy(i => i).ToList();

        private List<string> Keys() => _copies.GetWorkVersionsByWork(_works.FindById("W2").Id).Select(c => c.ForeignVersionId).ToList();

        [Test]
        public void should_give_the_paper_everything_the_preprint_had()
        {
            var preprint = _works.FindById("W1");
            var paper = _works.FindById("W2");
            var file = GivenFile("W1", Quality.PreprintPDF);
            _works.SetMonitored(new[] { preprint.Id }, true);
            Mocker.Resolve<IHistoryRepository>().Insert(new EntityHistory { ResearcherId = _researcher.Id, WorkId = preprint.Id, SourceTitle = "x", Date = DateTime.UtcNow, Quality = new QualityModel(Quality.PreprintPDF), EventType = EntityHistoryEventType.Grabbed });

            Merge();

            Library().Should().Equal("W2", "W3");
            var merged = _works.FindById("W2");
            merged.Citekey.Should().Be(paper.Citekey);
            merged.ArxivId.Should().Be("1701.02048");
            merged.Monitored.Should().BeTrue();
            Keys().Should().BeEquivalentTo("W2:S2", "W1:arxiv:1701.02048");
            _files.GetFilesByWork(merged.Id).Should().ContainSingle(f => f.Id == file.Id);
            _copies.GetWorkVersionsByWork(merged.Id).Single(c => c.Monitored).Id.Should().Be(file.VersionId);
            _history.GetByWork(merged.Id, null).Should().ContainSingle();

            Mocker.Resolve<IWorkMergeRepository>().All().Should().ContainSingle().Which.Should().Match<WorkMerge>(m =>
                m.ForeignWorkId == "W1" && m.MergedInto == "W2" && m.Citekey == preprint.Citekey && m.Monitored && !m.MergedIntoMonitored && m.FileIds.Single() == file.Id && m.HistoryIds.Count == 1);
        }

        [Test]
        public void a_refresh_should_not_bring_the_preprint_back()
        {
            var file = GivenFile("W1", Quality.PreprintPDF);
            Merge();

            Refresh();
            GivenListed("W2", "W3");
            Refresh();

            // The researcher is no longer credited on the paper, but it is still in the library
            GivenListed("W1", "W3");
            Refresh();

            Library().Should().Equal("W2", "W3");
            Keys().Should().BeEquivalentTo("W2:S2", "W1:arxiv:1701.02048");
            _works.FindById("W2").ArxivId.Should().Be("1701.02048");
            _files.GetFilesByWork(_works.FindById("W2").Id).Should().ContainSingle(f => f.Id == file.Id);
        }

        [Test]
        public void a_copy_both_have_should_be_kept_once_with_its_file()
        {
            _records[1].Locations.Add(Copy("submittedVersion", "https://arxiv.org/abs/1701.02048", "https://openalex.org/S1"));
            _records[1].Ids = _records[0].Ids;
            Refresh();
            var file = GivenFile("W1", Quality.PreprintPDF);

            Merge();

            Keys().Should().BeEquivalentTo("W2:S2", "W2:arxiv:1701.02048");
            _copies.GetWorkVersion(_files.Get(file.Id).VersionId).ForeignVersionId.Should().Be("W2:arxiv:1701.02048");

            Refresh();
            Keys().Should().BeEquivalentTo("W2:S2", "W2:arxiv:1701.02048");
        }

        [TestCase("", 0)]
        [TestCase("/recycle", 1)]
        public void should_only_remove_a_replaced_file_when_there_is_a_recycle_bin(string recycleBin, int removed)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.RecycleBin).Returns(recycleBin);
            var preprint = GivenFile("W1", Quality.PreprintPDF);
            var published = GivenFile("W2", Quality.PublishedPDF);

            Merge();

            Mocker.GetMock<IDeleteMediaFiles>().Verify(s => s.DeleteTrackFile(It.IsAny<Researcher>(), It.IsAny<WorkFile>()), Times.Exactly(removed));
            Mocker.GetMock<IDeleteMediaFiles>().Verify(s => s.DeleteTrackFile(It.IsAny<Researcher>(), It.Is<WorkFile>(f => f.Id == preprint.Id)), Times.Exactly(removed));
            _copies.GetWorkVersionsByWork(_works.FindById("W2").Id).Single(c => c.Monitored).Id.Should().Be(published.VersionId);
        }

        [Test]
        public void should_keep_a_file_of_the_preprint_that_is_not_known_to_be_worse()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.RecycleBin).Returns("/recycle");
            GivenFile("W1", Quality.PublishedPDF);
            GivenFile("W2", Quality.PublishedPDF);

            Merge();

            Mocker.GetMock<IDeleteMediaFiles>().VerifyNoOtherCalls();
            _files.GetFilesByWork(_works.FindById("W2").Id).Should().HaveCount(2);
        }

        [Test]
        public void should_wait_while_one_of_them_is_downloading()
        {
            Mocker.GetMock<IQueueService>().Setup(q => q.GetQueue()).Returns(new List<Core.Queue.Queue> { new () { Work = _works.FindById("W1") } });

            Merge();

            Library().Should().Equal("W1", "W2", "W3");
        }

        [Test]
        public void should_leave_a_work_with_a_pinned_version_alone()
        {
            var paper = _works.FindById("W2");
            paper.AnyVersionOk = false;
            _works.UpdateMany(new List<Work> { paper });

            Merge();

            Library().Should().Equal("W1", "W2", "W3");
        }

        [Test]
        public void should_never_merge_again_what_was_split()
        {
            Mocker.Resolve<IWorkMergeRepository>().Insert(new WorkMerge { ForeignWorkId = "W1", MergedInto = "W2", Title = Title, Split = true });

            Merge();
            Refresh();

            Library().Should().Equal("W1", "W2", "W3");
        }

        private void Split()
        {
            Mocker.Resolve<SplitWorkService>().Execute(new SplitWorkCommand { WorkId = _works.FindById("W2").Id, ForeignWorkId = "W1" });
        }

        private void ShouldShowOneVersionEach()
        {
            _copies.GetWorkVersionsByWork(_works.GetAllWorks().Select(b => b.Id)).GroupBy(c => c.WorkId).Should().HaveCount(3).And.OnlyContain(g => g.Count(c => c.Monitored) == 1);
        }

        [Test]
        public void a_split_should_bring_back_both_works_as_they_were()
        {
            var before = _works.FindById("W1");
            var file = GivenFile("W1", Quality.PreprintPDF);
            _works.SetMonitored(new[] { before.Id }, true);
            Mocker.Resolve<IHistoryRepository>().Insert(new EntityHistory { ResearcherId = _researcher.Id, WorkId = before.Id, SourceTitle = "x", Date = DateTime.UtcNow, Quality = new QualityModel(Quality.PreprintPDF), EventType = EntityHistoryEventType.Grabbed });
            Merge();

            Split();

            Library().Should().Equal("W1", "W2", "W3");
            var preprint = _works.FindById("W1");
            preprint.Citekey.Should().Be(before.Citekey);
            preprint.Monitored.Should().BeTrue();
            preprint.ArxivId.Should().Be("1701.02048");
            preprint.ResearcherMetadataId.Should().Be(before.ResearcherMetadataId);
            _files.GetFilesByWork(preprint.Id).Should().ContainSingle(f => f.Id == file.Id);
            _history.GetByWork(preprint.Id, null).Should().ContainSingle();

            var paper = _works.FindById("W2");
            paper.Monitored.Should().BeFalse();
            paper.ArxivId.Should().BeNull();
            Keys().Should().Equal("W2:S2");
            ShouldShowOneVersionEach();
        }

        [Test]
        public void a_split_should_last_through_refreshes()
        {
            Merge();
            Split();

            Refresh();
            Merge();

            Library().Should().Equal("W1", "W2", "W3");
            Keys().Should().Equal("W2:S2");
            ShouldShowOneVersionEach();
        }

        [Test]
        public void a_split_after_an_upgrade_should_leave_the_new_file_with_the_paper()
        {
            var preprint = GivenFile("W1", Quality.PreprintPDF);
            Merge();
            _files.Delete(preprint, DeleteMediaFileReason.Upgrade);
            var published = GivenFile("W2", Quality.PublishedPDF);
            published.VersionId = _copies.GetWorkVersionsByWork(_works.FindById("W2").Id).Single(c => c.VersionType == VersionType.Published).Id;
            _files.Update(published);

            Split();

            _files.GetFilesByWork(_works.FindById("W1").Id).Should().BeEmpty();
            _files.GetFilesByWork(_works.FindById("W2").Id).Should().ContainSingle(f => f.Id == published.Id);
            ShouldShowOneVersionEach();
        }

        [Test]
        public void a_split_should_give_back_the_file_of_a_copy_both_had()
        {
            _records[1].Locations.Add(Copy("submittedVersion", "https://arxiv.org/abs/1701.02048", "https://openalex.org/S1"));
            _records[1].Ids = _records[0].Ids;
            Refresh();
            var file = GivenFile("W1", Quality.PreprintPDF);
            Merge();

            Split();

            _files.GetFilesByWork(_works.FindById("W1").Id).Should().ContainSingle(f => f.Id == file.Id);
            _works.FindById("W2").ArxivId.Should().Be("1701.02048");
            ShouldShowOneVersionEach();

            Refresh();
            _files.GetFilesByWork(_works.FindById("W1").Id).Should().ContainSingle(f => f.Id == file.Id);
            _copies.GetWorkVersionsByWork(_works.FindById("W1").Id).Should().ContainSingle(c => c.ForeignVersionId == "W1:arxiv:1701.02048");
        }

        [Test]
        public void a_split_should_give_a_new_citekey_when_the_old_one_is_taken()
        {
            var key = _works.FindById("W1").Citekey;
            Merge();
            var other = _works.FindById("W3");
            other.Citekey = key;
            _works.UpdateMany(new List<Work> { other });

            Split();

            _works.FindById("W1").Citekey.Should().NotBeNullOrEmpty().And.NotBe(key);
        }

        [Test]
        public void searching_for_or_adding_the_preprint_should_find_the_paper()
        {
            Merge();
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.SearchWorks(It.IsAny<string>(), It.IsAny<int>())).Returns(_records.Take(2).ToList());

            Mocker.Resolve<ISearchForNewWork>().SearchForNewWork(Title, null).Select(b => b.ForeignWorkId).Should().Equal("W2");
            Mocker.Resolve<AddWorkService>().AddWork(new Work { ForeignWorkId = "W1" }).ForeignWorkId.Should().Be("W2");
            Library().Should().Equal("W2", "W3");
        }
    }
}
