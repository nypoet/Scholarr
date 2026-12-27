using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.AuthorRepositoryTests
{
    [TestFixture]

    public class ResearcherMetadataRepositoryFixture : DbTest<ResearcherMetadataRepository, ResearcherMetadata>
    {
        private ResearcherMetadataRepository _researcherMetadataRepo;
        private List<ResearcherMetadata> _metadataList;

        [SetUp]
        public void Setup()
        {
            _researcherMetadataRepo = Mocker.Resolve<ResearcherMetadataRepository>();
            _metadataList = Builder<ResearcherMetadata>.CreateListOfSize(10).All().With(x => x.Id = 0).BuildList();
        }

        [Test]
        public void upsert_many_should_insert_list_of_new()
        {
            var updated = _researcherMetadataRepo.UpsertMany(_metadataList);
            AllStoredModels.Should().HaveCount(_metadataList.Count);
            updated.Should().BeTrue();
        }

        [Test]
        public void upsert_many_should_upsert_existing_with_id_0()
        {
            var clone = _metadataList.JsonClone();
            var updated = _researcherMetadataRepo.UpsertMany(clone);

            updated.Should().BeTrue();
            AllStoredModels.Should().HaveCount(_metadataList.Count);

            updated = _researcherMetadataRepo.UpsertMany(_metadataList);
            updated.Should().BeFalse();
            AllStoredModels.Should().HaveCount(_metadataList.Count);
        }

        [Test]
        public void upsert_many_should_upsert_mixed_list_of_old_and_new()
        {
            var clone = _metadataList.Take(5).ToList().JsonClone();
            var updated = _researcherMetadataRepo.UpsertMany(clone);

            updated.Should().BeTrue();
            AllStoredModels.Should().HaveCount(clone.Count);

            updated = _researcherMetadataRepo.UpsertMany(_metadataList);
            updated.Should().BeTrue();
            AllStoredModels.Should().HaveCount(_metadataList.Count);
        }

        private static ResearcherMetadata Researcher(int? citations, int? hIndex, string institution) => new ()
        {
            ForeignResearcherId = "A5059809226",
            TitleSlug = "A5059809226",
            Name = "Thaier Hayajneh",
            SortName = "thaier hayajneh",
            NameLastFirst = "Hayajneh, Thaier",
            SortNameLastFirst = "hayajneh, thaier",
            CitationCount = citations,
            HIndex = hIndex,
            I10Index = hIndex,
            Disambiguation = institution
        };

        // A paper's author list only has names and IDs (#59)
        [Test]
        public void saving_a_researcher_from_a_paper_should_keep_their_numbers_and_institution()
        {
            _researcherMetadataRepo.UpsertMany(new List<ResearcherMetadata> { Researcher(5319, 32, "Fordham University") });
            _researcherMetadataRepo.UpsertMany(new List<ResearcherMetadata> { Researcher(null, null, null) });

            StoredModel.CitationCount.Should().Be(5319);
            StoredModel.HIndex.Should().Be(32);
            StoredModel.I10Index.Should().Be(32);
            StoredModel.Disambiguation.Should().Be("Fordham University");
        }

        [Test]
        public void a_refresh_should_replace_their_numbers_and_institution()
        {
            _researcherMetadataRepo.UpsertMany(new List<ResearcherMetadata> { Researcher(5319, 32, "Fordham University") });
            _researcherMetadataRepo.UpsertMany(new List<ResearcherMetadata> { Researcher(5320, 33, null) });

            StoredModel.CitationCount.Should().Be(5320);
            StoredModel.HIndex.Should().Be(33);
            StoredModel.Disambiguation.Should().BeNull();
        }
    }
}
