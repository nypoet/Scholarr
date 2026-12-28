using System.Collections.Generic;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Exceptions;
using Scholarr.Core.History;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class RefreshResearcherServiceFixture : CoreTest<RefreshResearcherService>
    {
        private Researcher _researcher;
        private Work _work1;
        private Work _work2;
        private List<Work> _works;
        private List<Work> _remoteWorks;

        [SetUp]
        public void Setup()
        {
            _work1 = Builder<Work>.CreateNew()
                .With(s => s.ForeignWorkId = "1")
                .Build();

            _work2 = Builder<Work>.CreateNew()
                .With(s => s.ForeignWorkId = "2")
                .Build();

            _works = new List<Work> { _work1, _work2 };

            _remoteWorks = _works.JsonClone();
            _remoteWorks.ForEach(x => x.Id = 0);

            var metadata = Builder<ResearcherMetadata>.CreateNew().Build();
            var collections = Builder<Collection>.CreateListOfSize(1).BuildList();
            var profile = Builder<MetadataProfile>.CreateNew().Build();

            _researcher = Builder<Researcher>.CreateNew()
                .With(a => a.Metadata = metadata)
                .With(a => a.Collections = collections)
                .With(a => a.MetadataProfile = profile)
                .Build();

            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                  .Setup(s => s.GetResearchers(new List<int> { _researcher.Id }))
                  .Returns(new List<Researcher> { _researcher });

            Mocker.GetMock<IWorkService>(MockBehavior.Strict)
                .Setup(s => s.InsertMany(It.IsAny<List<Work>>()));

            Mocker.GetMock<IMetadataProfileService>()
                .Setup(s => s.FilterWorks(It.IsAny<Researcher>(), It.IsAny<int>()))
                .Returns(_remoteWorks);

            Mocker.GetMock<IProvideResearcherInfo>()
                .Setup(s => s.GetResearcherInfo(It.IsAny<string>(), true))
                .Callback(() => { throw new ResearcherNotFoundException(_researcher.ForeignResearcherId); });

            Mocker.GetMock<IMediaFileService>()
                .Setup(x => x.GetFilesByResearcher(It.IsAny<int>()))
                .Returns(new List<WorkFile>());

            Mocker.GetMock<IHistoryService>()
                .Setup(x => x.GetByResearcher(It.IsAny<int>(), It.IsAny<EntityHistoryEventType?>()))
                .Returns(new List<EntityHistory>());

            Mocker.GetMock<IImportListExclusionService>()
                .Setup(x => x.FindByForeignId(It.IsAny<List<string>>()))
                .Returns(new List<ImportListExclusion>());

            Mocker.GetMock<IRootFolderService>()
                .Setup(x => x.All())
                .Returns(new List<RootFolder>());

            Mocker.GetMock<IMonitorNewWorkService>()
                .Setup(x => x.ShouldMonitorNewWork(It.IsAny<Work>(), It.IsAny<List<Work>>(), It.IsAny<NewItemMonitorTypes>()))
                .Returns(true);
        }

        private void GivenNewResearcherInfo(Researcher researcher)
        {
            Mocker.GetMock<IProvideResearcherInfo>()
                .Setup(s => s.GetResearcherInfo(_researcher.ForeignResearcherId, true))
                .Returns(researcher);
        }

        private void GivenResearcherFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(x => x.GetFilesByResearcher(It.IsAny<int>()))
                  .Returns(Builder<WorkFile>.CreateListOfSize(1).BuildList());
        }

        private void GivenWorksForRefresh(List<Work> works)
        {
            Mocker.GetMock<IWorkService>(MockBehavior.Strict)
                .Setup(s => s.GetWorksForRefresh(It.IsAny<int>(), It.IsAny<List<string>>()))
                .Returns(works);
        }

        private void AllowResearcherUpdate()
        {
            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .Setup(x => x.UpdateResearcher(It.IsAny<Researcher>()))
                .Returns((Researcher a) => a);
        }

        [Test]
        public void should_not_publish_researcher_updated_event_if_metadata_not_updated()
        {
            var newResearcherInfo = _researcher.JsonClone();
            newResearcherInfo.Metadata = _researcher.Metadata.Value.JsonClone();
            newResearcherInfo.Works = _remoteWorks;

            GivenNewResearcherInfo(newResearcherInfo);
            GivenWorksForRefresh(_works);
            AllowResearcherUpdate();

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            VerifyEventNotPublished<ResearcherUpdatedEvent>();
            VerifyEventPublished<ResearcherRefreshCompleteEvent>();
        }

        [Test]
        public void should_publish_researcher_updated_event_if_metadata_updated()
        {
            var newResearcherInfo = _researcher.JsonClone();
            newResearcherInfo.Metadata = _researcher.Metadata.Value.JsonClone();
            newResearcherInfo.Metadata.Value.Images = new List<MediaCover.MediaCover>
            {
                new MediaCover.MediaCover(MediaCover.MediaCoverTypes.Logo, "dummy")
            };
            newResearcherInfo.Works = _remoteWorks;

            GivenNewResearcherInfo(newResearcherInfo);
            GivenWorksForRefresh(new List<Work>());
            AllowResearcherUpdate();

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            VerifyEventPublished<ResearcherUpdatedEvent>();
            VerifyEventPublished<ResearcherRefreshCompleteEvent>();
        }

        [Test]
        public void should_call_new_work_monitor_service_when_adding_work()
        {
            var newWork = Builder<Work>.CreateNew()
                .With(x => x.Id = 0)
                .With(x => x.ForeignWorkId = "3")
                .Build();
            _remoteWorks.Add(newWork);

            var newResearcherInfo = _researcher.JsonClone();
            newResearcherInfo.Metadata = _researcher.Metadata.Value.JsonClone();
            newResearcherInfo.Works = _remoteWorks;

            GivenNewResearcherInfo(newResearcherInfo);
            GivenWorksForRefresh(_works);
            AllowResearcherUpdate();

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            Mocker.GetMock<IMonitorNewWorkService>()
                .Verify(x => x.ShouldMonitorNewWork(newWork, _works, _researcher.MonitorNewItems), Times.Once());
        }

        [Test]
        public void should_log_error_and_delete_if_musicbrainz_id_not_found_and_researcher_has_no_files()
        {
            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.DeleteResearcher(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>()));

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.IsAny<Researcher>()), Times.Never());

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.DeleteResearcher(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_delete_researcher_when_metadata_provider_is_unavailable()
        {
            // A provider failure is temporary: unlike "not found", it must never delete the author,
            // even when the researcher has no files.
            Mocker.GetMock<IProvideResearcherInfo>()
                .Setup(s => s.GetResearcherInfo(It.IsAny<string>(), true))
                .Throws(new MetadataProviderException(OpenAlexProvider.NotConfiguredMessage));

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.DeleteResearcher(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.IsAny<Researcher>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_log_error_but_not_delete_if_musicbrainz_id_not_found_and_researcher_has_files()
        {
            GivenResearcherFiles();
            GivenWorksForRefresh(new List<Work>());

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.IsAny<Researcher>()), Times.Never());

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.DeleteResearcher(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedErrors(2);
        }

        [Test]
        public void should_update_if_musicbrainz_id_changed_and_no_clash()
        {
            var newResearcherInfo = _researcher.JsonClone();
            newResearcherInfo.Metadata = _researcher.Metadata.Value.JsonClone();
            newResearcherInfo.Works = _remoteWorks;
            newResearcherInfo.ForeignResearcherId = _researcher.ForeignResearcherId + 1;
            newResearcherInfo.Metadata.Value.Id = 100;

            GivenNewResearcherInfo(newResearcherInfo);

            var seq = new MockSequence();

            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .Setup(x => x.FindById(newResearcherInfo.ForeignResearcherId))
                .Returns(default(Researcher));

            // Make sure that the researcher is updated before we refresh the works
            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.UpdateResearcher(It.IsAny<Researcher>()))
                .Returns((Researcher a) => a);

            Mocker.GetMock<IWorkService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.GetWorksForRefresh(It.IsAny<int>(), It.IsAny<List<string>>()))
                .Returns(new List<Work>());

            // Update called twice for a move/merge
            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.UpdateResearcher(It.IsAny<Researcher>()))
                .Returns((Researcher a) => a);

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.Is<Researcher>(s => s.ResearcherMetadataId == 100 && s.ForeignResearcherId == newResearcherInfo.ForeignResearcherId)),
                        Times.Exactly(2));
        }

        [Test]
        public void should_merge_if_musicbrainz_id_changed_and_new_id_already_exists()
        {
            var existing = _researcher;

            var clash = _researcher.JsonClone();
            clash.Id = 100;
            clash.Metadata = existing.Metadata.Value.JsonClone();
            clash.Metadata.Value.Id = 101;
            clash.Metadata.Value.ForeignResearcherId = clash.Metadata.Value.ForeignResearcherId + 1;

            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .Setup(x => x.FindById(clash.Metadata.Value.ForeignResearcherId))
                .Returns(clash);

            var newResearcherInfo = clash.JsonClone();
            newResearcherInfo.Metadata = clash.Metadata.Value.JsonClone();
            newResearcherInfo.Works = _remoteWorks;

            GivenNewResearcherInfo(newResearcherInfo);

            var seq = new MockSequence();

            // Make sure that the researcher is updated before we refresh the works
            Mocker.GetMock<IWorkService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.GetWorksByResearcher(existing.Id))
                .Returns(_works);

            Mocker.GetMock<IWorkService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.UpdateMany(It.IsAny<List<Work>>()));

            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.DeleteResearcher(existing.Id, It.IsAny<bool>(), false));

            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.UpdateResearcher(It.Is<Researcher>(a => a.Id == clash.Id)))
                .Returns((Researcher a) => a);

            Mocker.GetMock<IWorkService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.GetWorksForRefresh(clash.ResearcherMetadataId, It.IsAny<List<string>>()))
                .Returns(_works);

            // Update called twice for a move/merge
            Mocker.GetMock<IResearcherService>(MockBehavior.Strict)
                .InSequence(seq)
                .Setup(x => x.UpdateResearcher(It.IsAny<Researcher>()))
                .Returns((Researcher a) => a);

            Subject.Execute(new RefreshResearcherCommand(_researcher.Id));

            // the retained researcher gets updated
            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.Is<Researcher>(s => s.Id == clash.Id)), Times.Exactly(2));

            // the old one gets removed
            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.DeleteResearcher(existing.Id, false, false));

            Mocker.GetMock<IWorkService>()
                .Verify(v => v.UpdateMany(It.Is<List<Work>>(x => x.Count == _works.Count)));

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
