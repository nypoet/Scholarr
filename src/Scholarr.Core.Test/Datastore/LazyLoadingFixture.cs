using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore
{
    [TestFixture]
    public class LazyLoadingFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            SqlBuilderExtensions.LogSql = true;

            var profile = new QualityProfile
            {
                Name = "Test",
                Cutoff = Quality.MP3.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities()
            };

            profile = Db.Insert(profile);

            var metadata = Builder<ResearcherMetadata>.CreateNew()
                .With(v => v.Id = 0)
                .Build();
            Db.Insert(metadata);

            var researcher = Builder<Researcher>.CreateListOfSize(1)
                .All()
                .With(v => v.Id = 0)
                .With(v => v.QualityProfileId = profile.Id)
                .With(v => v.ResearcherMetadataId = metadata.Id)
                .BuildListOfNew();

            Db.InsertMany(researcher);

            var works = Builder<Work>.CreateListOfSize(3)
                .All()
                .With(v => v.Id = 0)
                .With(v => v.ResearcherMetadataId = metadata.Id)
                .BuildListOfNew();

            Db.InsertMany(works);

            var workVersions = new List<WorkVersion>();
            foreach (var work in works)
            {
                workVersions.Add(
                    Builder<WorkVersion>.CreateNew()
                    .With(v => v.Id = 0)
                    .With(v => v.WorkId = work.Id)
                    .With(v => v.ForeignVersionId = "test" + work.Id)
                    .Build());
            }

            Db.InsertMany(workVersions);

            var trackFiles = Builder<WorkFile>.CreateListOfSize(1)
                .All()
                .With(v => v.Id = 0)
                .With(v => v.VersionId = workVersions[0].Id)
                .With(v => v.Quality = new QualityModel())
                .BuildListOfNew();

            Db.InsertMany(trackFiles);
        }

        [Test]
        public void should_lazy_load_researcher_for_trackfile()
        {
            var db = Mocker.Resolve<IDatabase>();
            var tracks = db.Query<WorkFile>(new SqlBuilder(db.DatabaseType)).ToList();

            Assert.IsNotEmpty(tracks);
            foreach (var track in tracks)
            {
                Assert.IsFalse(track.Researcher.IsLoaded);
                Assert.IsNotNull(track.Researcher.Value);
                Assert.IsTrue(track.Researcher.IsLoaded);
                Assert.IsTrue(track.Researcher.Value.Metadata.IsLoaded);
            }
        }

        [Test]
        public void should_lazy_load_trackfile_if_not_joined()
        {
            var db = Mocker.Resolve<IDatabase>();
            var tracks = db.Query<Work>(new SqlBuilder(db.DatabaseType)).ToList();

            foreach (var track in tracks)
            {
                Assert.IsFalse(track.WorkFiles.IsLoaded);
                Assert.IsNotNull(track.WorkFiles.Value);
                Assert.IsTrue(track.WorkFiles.IsLoaded);
            }
        }

        [Test]
        public void should_explicit_load_everything_if_joined()
        {
            var db = Mocker.Resolve<IDatabase>();
            var files = MediaFileRepository.Query(db,
                                                  new SqlBuilder(db.DatabaseType)
                                                  .Join<WorkFile, WorkVersion>((t, a) => t.VersionId == a.Id)
                                                  .Join<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
                                                  .Join<Work, Researcher>((work, researcher) => work.ResearcherMetadataId == researcher.ResearcherMetadataId)
                                                  .Join<Researcher, ResearcherMetadata>((a, m) => a.ResearcherMetadataId == m.Id));

            Assert.IsNotEmpty(files);
            foreach (var file in files)
            {
                Assert.IsTrue(file.WorkVersion.IsLoaded);
                Assert.IsTrue(file.Researcher.IsLoaded);
                Assert.IsTrue(file.Researcher.Value.Metadata.IsLoaded);
            }
        }
    }
}
