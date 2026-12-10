using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    // #52: the PDF ladder, unknown < preprint (vN) < accepted manuscript < published version
    [TestFixture]
    public class PaperVersionUpgradeFixture : CoreTest<UpgradableSpecification>
    {
        private QualityProfile _papers;

        [SetUp]
        public void Setup()
        {
            _papers = new QualityProfile
            {
                UpgradeAllowed = true,
                Cutoff = Quality.PublishedPDF.Id,
                Items = Quality.DefaultQualityDefinitions
                    .OrderBy(d => d.Weight)
                    .Select(d => new QualityProfileQualityItem
                    {
                        Quality = d.Quality,
                        Allowed = d.Quality == Quality.PDF || d.Quality == Quality.PreprintPDF || d.Quality == Quality.AcceptedPDF || d.Quality == Quality.PublishedPDF
                    })
                    .ToList()
            };

            GivenPropers(ProperDownloadTypes.PreferAndUpgrade);
        }

        private void GivenPropers(ProperDownloadTypes type)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.DownloadPropersAndRepacks).Returns(type);
        }

        private static QualityModel Pdf(Quality quality, int version = 1)
        {
            return new QualityModel(quality, new Revision(version: version));
        }

        private bool IsUpgrade(QualityModel current, QualityModel candidate)
        {
            return Subject.IsUpgradable(_papers, current, new List<CustomFormat>(), candidate, new List<CustomFormat>());
        }

        [TestCase(1, 5)]
        [TestCase(5, 6)]
        [TestCase(6, 7)]
        [TestCase(1, 7)]
        public void higher_version_should_be_an_upgrade(int current, int candidate)
        {
            IsUpgrade(Pdf(Quality.FindById(current)), Pdf(Quality.FindById(candidate))).Should().BeTrue();
            IsUpgrade(Pdf(Quality.FindById(candidate)), Pdf(Quality.FindById(current))).Should().BeFalse();
        }

        [TestCase(ProperDownloadTypes.PreferAndUpgrade)]
        [TestCase(ProperDownloadTypes.DoNotUpgrade)]
        [TestCase(ProperDownloadTypes.DoNotPrefer)]
        public void newer_arxiv_version_should_replace_older_whatever_the_propers_setting(ProperDownloadTypes propers)
        {
            GivenPropers(propers);

            IsUpgrade(Pdf(Quality.PreprintPDF, 2), Pdf(Quality.PreprintPDF, 3)).Should().BeTrue();
            IsUpgrade(Pdf(Quality.PreprintPDF, 3), Pdf(Quality.PreprintPDF, 2)).Should().BeFalse();
        }

        // #70: a preprint without a version (preprints.org, SSRN) is revision 0
        [TestCase(ProperDownloadTypes.PreferAndUpgrade)]
        [TestCase(ProperDownloadTypes.DoNotUpgrade)]
        public void an_arxiv_copy_should_replace_a_preprint_without_a_version(ProperDownloadTypes propers)
        {
            GivenPropers(propers);

            IsUpgrade(Pdf(Quality.PreprintPDF, 0), Pdf(Quality.PreprintPDF, 1)).Should().BeTrue();
            IsUpgrade(Pdf(Quality.PreprintPDF, 1), Pdf(Quality.PreprintPDF, 0)).Should().BeFalse();
            IsUpgrade(Pdf(Quality.PreprintPDF, 0), Pdf(Quality.PreprintPDF, 0)).Should().BeFalse();
        }

        [Test]
        public void a_preprint_without_a_version_should_still_rank_by_its_kind()
        {
            IsUpgrade(Pdf(Quality.PDF), Pdf(Quality.PreprintPDF, 0)).Should().BeTrue();
            IsUpgrade(Pdf(Quality.PreprintPDF, 0), Pdf(Quality.AcceptedPDF)).Should().BeTrue();
            IsUpgrade(Pdf(Quality.AcceptedPDF), Pdf(Quality.PreprintPDF, 0)).Should().BeFalse();
        }

        [Test]
        public void any_newer_preprint_should_lose_to_an_accepted_manuscript()
        {
            IsUpgrade(Pdf(Quality.AcceptedPDF), Pdf(Quality.PreprintPDF, 9)).Should().BeFalse();
        }

        [Test]
        public void cutoff_should_be_met_only_by_the_published_version()
        {
            Subject.QualityCutoffNotMet(_papers, Pdf(Quality.AcceptedPDF)).Should().BeTrue();
            Subject.QualityCutoffNotMet(_papers, Pdf(Quality.PublishedPDF)).Should().BeFalse();
        }
    }
}
