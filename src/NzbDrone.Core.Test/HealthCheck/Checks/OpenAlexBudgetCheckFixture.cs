using System;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    // #79: a warning while OpenAlex's budget stops cached PDFs or pauses metadata
    [TestFixture]
    public class OpenAlexBudgetCheckFixture : CoreTest<OpenAlexBudgetCheck>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-key");
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.Current).Returns(new OpenAlexBudgetStatus { ResetsAt = DateTime.UtcNow.AddHours(3) });
            Mocker.GetMock<ILocalizationService>().Setup(s => s.GetLocalizedString(It.IsAny<string>())).Returns<string>(k => k + " {0}");
        }

        [Test]
        public void should_be_ok_with_budget_left()
        {
            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_warn_when_cached_pdfs_stop()
        {
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.CachedPdfsStopped).Returns(true);

            Subject.Check().ShouldBeWarning(wikiFragment: null);
        }

        [Test]
        public void should_warn_when_metadata_pauses()
        {
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.MetadataPaused).Returns(true);

            Subject.Check().ShouldBeWarning();
        }

        [Test]
        public void should_be_ok_without_an_openalex_key()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns(string.Empty);
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.MetadataPaused).Returns(true);

            Subject.Check().ShouldBeOk();
        }
    }
}
