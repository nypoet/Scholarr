using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.Author;
using Scholarr.Test.Common;

namespace Scholarr.Integration.Test.ApiTests
{
    [TestFixture]
    [Ignore("Waiting for metadata to be back again", Until = "2026-01-15 00:00:00Z")]
    public class ResearcherEditorFixture : IntegrationTest
    {
        private void GivenExistingResearcher()
        {
            WaitForCompletion(() => Profiles.All().Count > 0);

            foreach (var name in new[] { "Alien Ant Farm", "Kiss" })
            {
                var newResearcher = Researcher.Lookup(name).First();

                newResearcher.QualityProfileId = 1;
                newResearcher.MetadataProfileId = 1;
                newResearcher.Path = string.Format(@"C:\Test\{0}", name).AsOsAgnostic();

                Researcher.Post(newResearcher);
            }
        }

        [Test]
        public void should_be_able_to_update_multiple_researcher()
        {
            GivenExistingResearcher();

            var researcher = Researcher.All();

            var profile = Profiles.Get(1);
            profile.Id = 0;
            profile.Name = "Another profile";
            profile = Profiles.Post(profile);

            var researcherEditor = new AuthorEditorResource
            {
                QualityProfileId = profile.Id,
                AuthorIds = researcher.Select(o => o.Id).ToList()
            };

            var result = Researcher.Editor(researcherEditor);

            result.Should().HaveCount(2);
            result.TrueForAll(s => s.QualityProfileId == profile.Id).Should().BeTrue();
        }
    }
}
