using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.Author;
using Scholarr.Test.Common;

namespace Scholarr.Integration.Test.ApiTests
{
    [TestFixture]
    [Ignore("Waiting for metadata to be back again", Until = "2026-01-15 00:00:00Z")]
    public class AuthorEditorFixture : IntegrationTest
    {
        private void GivenExistingAuthor()
        {
            WaitForCompletion(() => Profiles.All().Count > 0);

            foreach (var name in new[] { "Alien Ant Farm", "Kiss" })
            {
                var newAuthor = Author.Lookup(name).First();

                newAuthor.QualityProfileId = 1;
                newAuthor.MetadataProfileId = 1;
                newAuthor.Path = string.Format(@"C:\Test\{0}", name).AsOsAgnostic();

                Author.Post(newAuthor);
            }
        }

        [Test]
        public void should_be_able_to_update_multiple_author()
        {
            GivenExistingAuthor();

            var author = Author.All();

            var profile = Profiles.Get(1);
            profile.Id = 0;
            profile.Name = "Another profile";
            profile = Profiles.Post(profile);

            var authorEditor = new AuthorEditorResource
            {
                QualityProfileId = profile.Id,
                AuthorIds = author.Select(o => o.Id).ToList()
            };

            var result = Author.Editor(authorEditor);

            result.Should().HaveCount(2);
            result.TrueForAll(s => s.QualityProfileId == profile.Id).Should().BeTrue();
        }
    }
}
