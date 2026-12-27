using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Configuration;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class UpgradeSpecificationFixture : CoreTest<UpgradableSpecification>
    {
        public static object[] IsUpgradeTestCases =
        {
            new object[] { Quality.AZW3, 1, Quality.AZW3, 2, Quality.AZW3, true },
            new object[] { Quality.MP3, 1, Quality.MP3, 2, Quality.MP3, true },
            new object[] { Quality.MP3, 1, Quality.MP3, 1, Quality.MP3, false },
            new object[] { Quality.MP3, 1, Quality.AZW3, 2, Quality.MP3, false },
            new object[] { Quality.MP3, 1, Quality.AZW3, 2, Quality.MP3, false },
            new object[] { Quality.MP3, 1, Quality.MP3, 1, Quality.MP3, false }
        };

        private void GivenAutoDownloadPropers(ProperDownloadTypes type)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.DownloadPropersAndRepacks)
                  .Returns(type);
        }

        [Test]
        [TestCaseSource(nameof(IsUpgradeTestCases))]
        public void IsUpgradeTest(Quality current, int currentVersion, Quality newQuality, int newVersion, Quality cutoff, bool expected)
        {
            GivenAutoDownloadPropers(ProperDownloadTypes.PreferAndUpgrade);

            var profile = new QualityProfile
            {
                UpgradeAllowed = true,
                Items = Qualities.QualityFixture.GetDefaultQualities()
            };

            Subject.IsUpgradable(
                        profile,
                        new QualityModel(current, new Revision(version: currentVersion)),
                        new List<CustomFormat>(),
                        new QualityModel(newQuality, new Revision(version: newVersion)),
                        new List<CustomFormat>())
                   .Should().Be(expected);
        }

        [Test]
        public void should_return_true_if_proper_and_download_propers_is_do_not_download()
        {
            GivenAutoDownloadPropers(ProperDownloadTypes.DoNotUpgrade);

            var profile = new QualityProfile
            {
                Items = Qualities.QualityFixture.GetDefaultQualities(),
            };

            Subject.IsUpgradable(
                        profile,
                        new QualityModel(Quality.MP3, new Revision(version: 1)),
                        new List<CustomFormat>(),
                        new QualityModel(Quality.MP3, new Revision(version: 2)),
                        new List<CustomFormat>())
                    .Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_proper_and_autoDownloadPropers_is_do_not_prefer()
        {
            GivenAutoDownloadPropers(ProperDownloadTypes.DoNotPrefer);

            var profile = new QualityProfile
            {
                Items = Qualities.QualityFixture.GetDefaultQualities(),
            };

            Subject.IsUpgradable(
                        profile,
                        new QualityModel(Quality.MP3, new Revision(version: 1)),
                        new List<CustomFormat>(),
                        new QualityModel(Quality.MP3, new Revision(version: 2)),
                        new List<CustomFormat>())
                    .Should().BeFalse();
        }
    }
}
