using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.Indexers.Torznab;
using NzbDrone.Core.Localization;
using NzbDrone.Test.Common;
using Scholarr.Http.ClientSchema;

namespace NzbDrone.Api.Test.Indexers
{
    // Prowlarr adds Scholarr as a Readarr app (docs/prowlarr.md, #66). It reads the Newznab and Torznab
    // entries of /api/v1/indexer/schema, sets these fields by name and posts the result back, so
    // renaming any of them breaks indexer sync.
    [TestFixture]
    public class ProwlarrSyncFieldsFixture : TestBase
    {
        private static readonly string[] NewznabFields = { "baseUrl", "apiPath", "apiKey", "categories" };

        private static readonly string[] TorznabFields =
        {
            "minimumSeeders",
            "seedCriteria.seedRatio",
            "seedCriteria.seedTime",
            "seedCriteria.discographySeedTime",
            "rejectBlocklistedTorrentHashesWhileGrabbing"
        };

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns<string, Dictionary<string, object>>((s, d) => s);

            SchemaBuilder.Initialize(Mocker.Container);
        }

        [Test]
        public void newznab_should_have_the_fields_prowlarr_sets()
        {
            var fields = SchemaBuilder.ToSchema(new NewznabSettings());

            fields.Select(f => f.Name).Should().Contain(NewznabFields);
            typeof(Newznab).Name.Should().Be("Newznab");
        }

        [Test]
        public void torznab_should_have_the_fields_prowlarr_sets()
        {
            var fields = SchemaBuilder.ToSchema(new TorznabSettings());

            fields.Select(f => f.Name).Should().Contain(NewznabFields.Concat(TorznabFields));
            typeof(Torznab).Name.Should().Be("Torznab");
        }

        [Test]
        public void torznab_should_read_back_what_prowlarr_sets()
        {
            var fields = SchemaBuilder.ToSchema(new TorznabSettings());

            void Set(string name, object value) => fields.Single(f => f.Name == name).Value = value;

            Set("baseUrl", "http://prowlarr:9696/1/");
            Set("apiPath", "/api");
            Set("apiKey", "prowlarrkey");
            Set("categories", new[] { 7000, 7020 });
            Set("minimumSeeders", 3);
            Set("seedCriteria.seedRatio", 1.5);
            Set("seedCriteria.seedTime", 60);
            Set("seedCriteria.discographySeedTime", 120);
            Set("rejectBlocklistedTorrentHashesWhileGrabbing", true);

            // As Prowlarr posts it and the API reads it: values arrive as JSON
            var posted = STJson.Deserialize<List<Field>>(STJson.ToJson(fields));
            var settings = SchemaBuilder.ReadFromSchema<TorznabSettings>(posted);

            settings.BaseUrl.Should().Be("http://prowlarr:9696/1/");
            settings.ApiPath.Should().Be("/api");
            settings.ApiKey.Should().Be("prowlarrkey");
            settings.Categories.Should().Equal(7000, 7020);
            settings.MinimumSeeders.Should().Be(3);
            settings.SeedCriteria.SeedRatio.Should().Be(1.5);
            settings.SeedCriteria.SeedTime.Should().Be(60);
            settings.SeedCriteria.DiscographySeedTime.Should().Be(120);
            settings.RejectBlocklistedTorrentHashesWhileGrabbing.Should().BeTrue();
        }
    }
}
