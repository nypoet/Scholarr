using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;

namespace Scholarr.Integration.Test.ApiTests
{
    [TestFixture]
    [Ignore("Waiting for metadata to be back again", Until = "2026-01-15 00:00:00Z")]
    public class ResearcherFixture : IntegrationTest
    {
        [Test]
        [Order(0)]
        public void add_researcher_with_tags_should_store_them()
        {
            EnsureNoResearcher("14586394", "Andrew Hunter Murray");
            var tag = EnsureTag("abc");

            var researcher = Researcher.Lookup("edition:43765115").Single();

            researcher.QualityProfileId = 1;
            researcher.MetadataProfileId = 1;
            researcher.Path = Path.Combine(ResearcherRootFolder, researcher.AuthorName);
            researcher.Tags = new HashSet<int>();
            researcher.Tags.Add(tag.Id);

            var result = Researcher.Post(researcher);

            result.Should().NotBeNull();
            result.Tags.Should().Equal(tag.Id);
        }

        [Test]
        [Order(0)]
        public void add_researcher_without_profileid_should_return_badrequest()
        {
            EnsureNoResearcher("14586394", "Andrew Hunter Murray");

            var researcher = Researcher.Lookup("edition:43765115").Single();

            researcher.Path = Path.Combine(ResearcherRootFolder, researcher.AuthorName);

            Researcher.InvalidPost(researcher);
        }

        [Test]
        [Order(0)]
        public void add_researcher_without_path_should_return_badrequest()
        {
            EnsureNoResearcher("14586394", "Andrew Hunter Murray");

            var researcher = Researcher.Lookup("edition:43765115").Single();

            researcher.QualityProfileId = 1;

            Researcher.InvalidPost(researcher);
        }

        [Test]
        [Order(1)]
        public void add_researcher()
        {
            EnsureNoResearcher("14586394", "Andrew Hunter Murray");

            var researcher = Researcher.Lookup("edition:43765115").Single();

            researcher.QualityProfileId = 1;
            researcher.MetadataProfileId = 1;
            researcher.Path = Path.Combine(ResearcherRootFolder, researcher.AuthorName);

            var result = Researcher.Post(researcher);

            result.Should().NotBeNull();
            result.Id.Should().NotBe(0);
            result.QualityProfileId.Should().Be(1);
            result.MetadataProfileId.Should().Be(1);
            result.Path.Should().Be(Path.Combine(ResearcherRootFolder, researcher.AuthorName));
        }

        [Test]
        [Order(2)]
        public void get_all_researcher()
        {
            EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray");
            EnsureResearcher("383606", "16160797", "Robert Galbraith");

            var researchers = Researcher.All();

            researchers.Should().NotBeNullOrEmpty();
            researchers.Should().Contain(v => v.ForeignAuthorId == "14586394");
            researchers.Should().Contain(v => v.ForeignAuthorId == "383606");
        }

        [Test]
        [Order(2)]
        public void get_researcher_by_id()
        {
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray");

            var result = Researcher.Get(researcher.Id);

            result.ForeignAuthorId.Should().Be("14586394");
        }

        [Test]
        public void get_researcher_by_unknown_id_should_return_404()
        {
            var result = Researcher.InvalidGet(1000000);
        }

        [Test]
        [Order(2)]
        public void update_researcher_profile_id()
        {
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray");

            var profileId = 1;
            if (researcher.QualityProfileId == profileId)
            {
                profileId = 2;
            }

            researcher.QualityProfileId = profileId;

            var result = Researcher.Put(researcher);

            Researcher.Get(researcher.Id).QualityProfileId.Should().Be(profileId);
        }

        [Test]
        [Order(3)]
        public void update_researcher_monitored()
        {
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray", false);

            researcher.Monitored.Should().BeFalse();

            researcher.Monitored = true;

            var result = Researcher.Put(researcher);

            result.Monitored.Should().BeTrue();
        }

        [Test]
        [Order(3)]
        public void update_researcher_tags()
        {
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray");
            var tag = EnsureTag("abc");

            if (researcher.Tags.Contains(tag.Id))
            {
                researcher.Tags.Remove(tag.Id);

                var result = Researcher.Put(researcher);
                Researcher.Get(researcher.Id).Tags.Should().NotContain(tag.Id);
            }
            else
            {
                researcher.Tags.Add(tag.Id);

                var result = Researcher.Put(researcher);
                Researcher.Get(researcher.Id).Tags.Should().Contain(tag.Id);
            }
        }

        [Test]
        [Order(4)]
        public void delete_researcher()
        {
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray");

            Researcher.Get(researcher.Id).Should().NotBeNull();

            Researcher.Delete(researcher.Id);

            Researcher.All().Should().NotContain(v => v.ForeignAuthorId == "14586394");
        }
    }
}
