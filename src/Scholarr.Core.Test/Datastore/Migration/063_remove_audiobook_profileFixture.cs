using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class remove_audiobook_profileFixture : MigrationTest<remove_audiobook_profile>
    {
        private static readonly int[] Order = { 0, 1, 5, 6, 7, 2, 3, 4, 13, 10, 12, 11 };
        private static readonly int[] Audio = { 13, 10, 12, 11 };

        private static string Items(IEnumerable<int> order, params int[] ticked)
        {
            return JsonSerializer.Serialize(order.Select(q => new { quality = q, items = new List<int>(), allowed = ticked.Contains(q) }));
        }

        private static void GivenProfile(remove_audiobook_profile m, int id, string name, string items = null, int cutoff = 10, bool upgrades = false, string formats = "[]", int minScore = 0)
        {
            m.Insert.IntoTable("QualityProfiles").Row(new
            {
                Id = id,
                Name = name,
                Cutoff = cutoff,
                Items = items ?? Items(Order, Audio),
                UpgradeAllowed = upgrades,
                FormatItems = formats,
                MinFormatScore = minScore,
                CutoffFormatScore = 0
            });
        }

        private List<string> Migrate(Action<remove_audiobook_profile> given)
        {
            return WithMigrationTestDb(given).Query<Profile171>("SELECT \"Name\" FROM \"QualityProfiles\" ORDER BY \"Id\"").Select(p => p.Name).ToList();
        }

        [TestCase("[]")]
        [TestCase("[{ \"format\": 1, \"score\": 0 }]")]
        public void should_remove_it_when_unused_and_unchanged(string formats)
        {
            Migrate(m =>
            {
                GivenProfile(m, 1, "Papers");
                GivenProfile(m, 2, "Audiobook", formats: formats);
            }).Should().Equal("Papers");
        }

        [Test]
        public void should_keep_it_for_a_researcher()
        {
            Migrate(m =>
            {
                GivenProfile(m, 1, "Papers");
                GivenProfile(m, 2, "Audiobook");
                m.Insert.IntoTable("Authors").Row(new { CleanName = "thaierhayajneh", Path = "/papers/hayajneh", Monitored = true, AuthorMetadataId = 1, QualityProfileId = 2, MetadataProfileId = 1, MonitorNewItems = 0 });
            }).Should().Equal("Papers", "Audiobook");
        }

        [Test]
        public void should_keep_it_for_an_import_list()
        {
            Migrate(m =>
            {
                GivenProfile(m, 1, "Papers");
                GivenProfile(m, 2, "Audiobook");
                m.Insert.IntoTable("ImportLists").Row(new { Name = "List", Implementation = "OpenAlex", RootFolderPath = "/papers", ShouldMonitor = 0, ProfileId = 2, MetadataProfileId = 1 });
            }).Should().Equal("Papers", "Audiobook");
        }

        [Test]
        public void should_keep_it_for_a_root_folder()
        {
            Migrate(m =>
            {
                GivenProfile(m, 1, "Papers");
                GivenProfile(m, 2, "Audiobook");
                m.Insert.IntoTable("RootFolders").Row(new { Path = "/papers", Name = "Papers", DefaultMetadataProfileId = 1, DefaultQualityProfileId = 2, DefaultMonitorOption = 0, DefaultNewItemMonitorOption = 0, DefaultTags = "[]" });
            }).Should().Equal("Papers", "Audiobook");
        }

        [Test]
        public void should_keep_it_when_it_was_changed()
        {
            void Kept(Action<remove_audiobook_profile> given)
            {
                Migrate(m =>
                {
                    GivenProfile(m, 1, "Papers");
                    given(m);
                }).Should().Equal("Papers", "Audiobook");
            }

            Kept(m => GivenProfile(m, 2, "Audiobook", items: Items(Order, 10)));
            Kept(m => GivenProfile(m, 2, "Audiobook", items: Items(Order.Reverse(), Audio)));
            Kept(m => GivenProfile(m, 2, "Audiobook", cutoff: 11));
            Kept(m => GivenProfile(m, 2, "Audiobook", upgrades: true));
            Kept(m => GivenProfile(m, 2, "Audiobook", minScore: 5));
            Kept(m => GivenProfile(m, 2, "Audiobook", formats: "[{ \"format\": 1, \"score\": 10 }]"));
        }

        [Test]
        public void should_keep_it_when_it_is_the_only_profile()
        {
            Migrate(m => GivenProfile(m, 2, "Audiobook")).Should().Equal("Audiobook");
        }

        private class Profile171
        {
            public string Name { get; set; }
        }
    }
}
