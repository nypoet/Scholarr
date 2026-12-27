using System;
using System.Collections.Generic;
using System.Data.SQLite;
using FizzWare.NBuilder;
using FluentAssertions;
using Npgsql;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.AuthorRepositoryTests
{
    [TestFixture]

    public class ResearcherRepositoryFixture : DbTest<ResearcherRepository, Researcher>
    {
        private ResearcherRepository _researcherRepo;
        private ResearcherMetadataRepository _researcherMetadataRepo;

        [SetUp]
        public void Setup()
        {
            _researcherRepo = Mocker.Resolve<ResearcherRepository>();
            _researcherMetadataRepo = Mocker.Resolve<ResearcherMetadataRepository>();
        }

        private void AddResearcher(string name, string foreignId, List<string> oldIds = null)
        {
            if (oldIds == null)
            {
                oldIds = new List<string>();
            }

            var metadata = Builder<ResearcherMetadata>.CreateNew()
                .With(a => a.Id = 0)
                .With(a => a.Name = name)
                .With(a => a.TitleSlug = foreignId)
                .BuildNew();

            var researcher = Builder<Researcher>.CreateNew()
                .With(a => a.Id = 0)
                .With(a => a.Metadata = metadata)
                .With(a => a.CleanName = Parser.Parser.CleanResearcherName(name))
                .With(a => a.ForeignResearcherId = foreignId)
                .BuildNew();

            _researcherMetadataRepo.Insert(metadata);
            researcher.ResearcherMetadataId = metadata.Id;
            _researcherRepo.Insert(researcher);
        }

        private void GivenResearchers()
        {
            AddResearcher("The Black Eyed Peas", "d5be5333-4171-427e-8e12-732087c6b78e");
            AddResearcher("The Black Keys", "d15721d8-56b4-453d-b506-fc915b14cba2", new List<string> { "6f2ed437-825c-4cea-bb58-bf7688c6317a" });
        }

        [Test]
        public void should_lazyload_profiles()
        {
            var profile = new QualityProfile
            {
                Items = Qualities.QualityFixture.GetDefaultQualities(Quality.FLAC, Quality.MP3, Quality.MP3),

                Cutoff = Quality.FLAC.Id,
                Name = "TestProfile"
            };

            var metaProfile = new MetadataProfile
            {
                Name = "TestProfile"
            };

            Mocker.Resolve<QualityProfileRepository>().Insert(profile);
            Mocker.Resolve<MetadataProfileRepository>().Insert(metaProfile);

            var researcher = Builder<Researcher>.CreateNew().BuildNew();
            researcher.QualityProfileId = profile.Id;
            researcher.MetadataProfileId = metaProfile.Id;

            Subject.Insert(researcher);

            StoredModel.QualityProfile.Should().NotBeNull();
            StoredModel.MetadataProfile.Should().NotBeNull();
        }

        [TestCase("The Black Eyed Peas")]
        [TestCase("The Black Keys")]
        public void should_find_researcher_in_db_by_name(string name)
        {
            GivenResearchers();
            var researcher = _researcherRepo.FindByName(Parser.Parser.CleanResearcherName(name));

            researcher.Should().NotBeNull();
            researcher.Name.Should().Be(name);
        }

        [Test]
        public void should_find_researcher_in_by_id()
        {
            GivenResearchers();
            var researcher = _researcherRepo.FindById("d5be5333-4171-427e-8e12-732087c6b78e");

            researcher.Should().NotBeNull();
            researcher.ForeignResearcherId.Should().Be("d5be5333-4171-427e-8e12-732087c6b78e");
        }

        [Test]
        public void should_not_find_author_if_multiple_authors_have_same_name()
        {
            GivenResearchers();

            var name = "Alice Cooper";
            AddResearcher(name, "ee58c59f-8e7f-4430-b8ca-236c4d3745ae");
            AddResearcher(name, "4d7928cd-7ed2-4282-8c29-c0c9f966f1bd");

            _researcherRepo.All().Should().HaveCount(4);

            var researcher = _researcherRepo.FindByName(Parser.Parser.CleanResearcherName(name));
            researcher.Should().BeNull();
        }

        [Test]
        public void should_throw_sql_exception_adding_duplicate_researcher()
        {
            var name = "test";
            var metadata = Builder<ResearcherMetadata>.CreateNew()
                .With(a => a.Id = 0)
                .With(a => a.Name = name)
                .BuildNew();

            var researcher1 = Builder<Researcher>.CreateNew()
                .With(a => a.Id = 0)
                .With(a => a.Metadata = metadata)
                .With(a => a.CleanName = Parser.Parser.CleanResearcherName(name))
                .BuildNew();

            var researcher2 = researcher1.JsonClone();
            researcher2.Metadata = metadata;

            _researcherMetadataRepo.Insert(metadata);
            _researcherRepo.Insert(researcher1);

            Action insertDupe = () => _researcherRepo.Insert(researcher2);
            if (Db.DatabaseType == DatabaseType.PostgreSQL)
            {
                insertDupe.Should().Throw<PostgresException>();
            }
            else
            {
                insertDupe.Should().Throw<SQLiteException>();
            }
        }
    }
}
