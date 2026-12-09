using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class version_qualitiesFixture : MigrationTest<version_qualities>
    {
        // Readarr's default item order, with an optional group like the UI makes
        private static string Items(Dictionary<int, bool> allowed, bool groupPdfAndEpub = false)
        {
            var order = new[] { 0, 1, 2, 3, 4, 13, 10, 12, 11 };
            var items = new List<object>();

            foreach (var q in order)
            {
                if (groupPdfAndEpub && q == 3)
                {
                    continue;
                }

                if (groupPdfAndEpub && q == 1)
                {
                    items.Add(new { id = 1000, name = "Text", allowed = true, items = new[] { new { quality = 1, items = new object[0], allowed = true }, new { quality = 3, items = new object[0], allowed = true } } });
                    continue;
                }

                items.Add(new { quality = q, items = new object[0], allowed = allowed.GetValueOrDefault(q) });
            }

            return JsonSerializer.Serialize(items);
        }

        private List<Profile50> Migrate(params (string Name, int Cutoff, string Items)[] profiles)
        {
            var db = WithMigrationTestDb(c =>
            {
                foreach (var p in profiles)
                {
                    c.Insert.IntoTable("QualityProfiles").Row(new { Name = p.Name, Cutoff = p.Cutoff, UpgradeAllowed = false, Items = p.Items });
                }

                c.Insert.IntoTable("QualityDefinitions").Row(new { Quality = 1, Title = "PDF", MinSize = 0, MaxSize = 350 });
            });

            db.Query<Definition50>("SELECT \"Title\" FROM \"QualityDefinitions\" WHERE \"Quality\" = 1").Single().Title.Should().Be("PDF (unknown version)");

            return db.Query<Profile50>("SELECT \"Name\", \"Cutoff\", \"UpgradeAllowed\", \"Items\" FROM \"QualityProfiles\" ORDER BY \"Id\"");
        }

        private static List<(int Quality, bool Allowed)> Flat(string items)
        {
            var result = new List<(int, bool)>();

            void Walk(JsonElement array)
            {
                foreach (var item in array.EnumerateArray())
                {
                    if (item.TryGetProperty("quality", out var q) && q.ValueKind == JsonValueKind.Number)
                    {
                        result.Add((q.GetInt32(), item.GetProperty("allowed").GetBoolean()));
                    }

                    Walk(item.GetProperty("items"));
                }
            }

            Walk(JsonDocument.Parse(items).RootElement);
            return result;
        }

        [Test]
        public void should_turn_ebook_into_papers_with_the_pdf_ladder()
        {
            var profile = Migrate(("eBook", 2, Items(new Dictionary<int, bool> { [2] = true, [3] = true, [4] = true }))).Single();

            profile.Name.Should().Be("Papers");
            profile.Cutoff.Should().Be(7);
            profile.UpgradeAllowed.Should().BeTrue();

            var items = Flat(profile.Items);
            items.Select(i => i.Quality).Should().Equal(0, 1, 5, 6, 7, 2, 3, 4, 13, 10, 12, 11);
            items.Where(i => i.Allowed).Select(i => i.Quality).Should().Equal(1, 5, 6, 7);
        }

        [Test]
        public void should_rename_spoken_and_keep_its_choices()
        {
            var profile = Migrate(("Spoken", 10, Items(new Dictionary<int, bool> { [13] = true, [10] = true, [12] = true, [11] = true }))).Single();

            profile.Name.Should().Be("Audiobook");
            profile.Cutoff.Should().Be(10);
            profile.UpgradeAllowed.Should().BeFalse();
            Flat(profile.Items).Where(i => i.Allowed).Select(i => i.Quality).Should().Equal(13, 10, 12, 11);
        }

        [Test]
        public void own_profile_should_get_the_new_qualities_turned_off_after_a_pdf_group()
        {
            var profile = Migrate(("Mine", 1000, Items(new Dictionary<int, bool>(), groupPdfAndEpub: true))).Single();

            profile.Name.Should().Be("Mine");
            profile.Cutoff.Should().Be(1000);

            var items = Flat(profile.Items);
            items.Select(i => i.Quality).Should().Equal(0, 1, 3, 5, 6, 7, 2, 4, 13, 10, 12, 11);
            items.Where(i => i.Allowed).Select(i => i.Quality).Should().Equal(1, 3);
        }

        [Test]
        public void should_not_rename_ebook_when_papers_already_exists()
        {
            var profiles = Migrate(("eBook", 2, Items(new Dictionary<int, bool> { [2] = true })), ("Papers", 1, Items(new Dictionary<int, bool> { [1] = true })));

            profiles.Select(p => p.Name).Should().Equal("eBook", "Papers");
            Flat(profiles[0].Items).Where(i => i.Allowed).Select(i => i.Quality).Should().Equal(2);
        }

        private class Definition50
        {
            public string Title { get; set; }
        }

        private class Profile50
        {
            public string Name { get; set; }
            public int Cutoff { get; set; }
            public bool UpgradeAllowed { get; set; }
            public string Items { get; set; }
        }
    }
}
