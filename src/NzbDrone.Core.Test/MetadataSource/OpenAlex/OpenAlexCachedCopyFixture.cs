using System;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.OpenAlex
{
    // #69: when Direct may fetch OpenAlex's cached copy of a work, with Hayajneh's MDPI paper
    [TestFixture]
    public class OpenAlexCachedCopyFixture : CoreTest<OpenAlexCachedCopy>
    {
        private const string Work = "W2900574807";
        private const string Published = "Thaier S. Hayajneh - Biometric Authentication and Verification for Medical Cyber Physical Systems (2018) [Published Version, www.mdpi.com] PDF";

        private WorkResource _work;
        private OpenAlexBudgetStatus _budget;

        [SetUp]
        public void Setup()
        {
            _work = new WorkResource
            {
                Id = "https://openalex.org/" + Work,
                OpenAccess = new OpenAccessResource { IsOa = true },
                HasContent = new HasContentResource { Pdf = true },
                BestOaLocation = new LocationResource { IsOa = true, Version = "publishedVersion" }
            };
            _budget = new OpenAlexBudgetStatus();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("sEcReT key");
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetWork(Work)).Returns(() => _work);
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.Current).Returns(() => _budget);
        }

        private CachedCopy Find(string title = Published, string work = "https://openalex.org/" + Work)
        {
            return Subject.Find(work, title);
        }

        [Test]
        public void should_offer_the_cached_pdf_of_an_open_work_of_the_same_version()
        {
            Find().Url.Should().Be("https://content.openalex.org/works/W2900574807.pdf?api_key=sEcReT%20key");
        }

        [TestCase("[Preprint, www.preprints.org]", "submittedVersion")]
        [TestCase("[Accepted Manuscript, repository.fordham.edu]", "acceptedVersion")]
        public void should_match_each_version(string label, string version)
        {
            _work.BestOaLocation.Version = version;

            Find(Published.Replace("[Published Version, www.mdpi.com]", label)).Url.Should().NotBeNull();
        }

        [Test]
        public void should_refuse_another_version()
        {
            _work.BestOaLocation.Version = "acceptedVersion";

            Find().Should().BeEquivalentTo(new CachedCopy { Reason = "OpenAlex's cached PDF may be another version" });
        }

        [Test]
        public void should_refuse_a_copy_of_unknown_version_without_asking_openalex()
        {
            Find("Thaier S. Hayajneh - Biometric Authentication (2018) [www.mdpi.com] PDF").Url.Should().BeNull();

            Mocker.GetMock<IOpenAlexProxy>().Verify(p => p.GetWork(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_refuse_a_work_that_is_not_open_access()
        {
            _work.OpenAccess.IsOa = false;

            Find().Reason.Should().Be("OpenAlex does not mark the work as open access");
        }

        [Test]
        public void should_refuse_a_work_without_a_cached_pdf()
        {
            _work.HasContent = null;

            Find().Reason.Should().Be("OpenAlex has no cached PDF of the work");
        }

        [Test]
        public void should_refuse_an_unknown_work()
        {
            _work = null;

            Find().Reason.Should().Be("OpenAlex does not know the work");
        }

        [Test]
        public void should_refuse_without_a_key_or_an_openalex_id()
        {
            Find(work: "doi:10.3390/electronics7120436").Url.Should().BeNull();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns(string.Empty);
            Find().Reason.Should().Be("no OpenAlex API key is configured");

            Mocker.GetMock<IOpenAlexProxy>().Verify(p => p.GetWork(It.IsAny<string>()), Times.Never());
        }

        // #79: the budget decides; see OpenAlexBudgetFixture
        [Test]
        public void should_keep_a_quarter_of_the_budget_back()
        {
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.CachedPdfsStopped).Returns(true);
            Find().Reason.Should().Be("less than $0.25 of today's OpenAlex budget would be left");
            Mocker.GetMock<IOpenAlexProxy>().Verify(p => p.GetWork(It.IsAny<string>()), Times.Never());

            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.CachedPdfsStopped).Returns(false);
            Find().Url.Should().NotBeNull();
        }

        [Test]
        public void should_check_the_budget_again_after_the_lookup()
        {
            var stopped = false;
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.CachedPdfsStopped).Returns(() => stopped);
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetWork(Work)).Returns(() =>
            {
                stopped = true;
                return _work;
            });

            Find().Url.Should().BeNull();
        }

        [Test]
        public void a_downloaded_cached_pdf_should_count_against_the_budget()
        {
            Subject.Downloaded();

            Mocker.GetMock<IOpenAlexBudget>().Verify(b => b.RecordCachedPdf(), Times.Once());
        }

        [Test]
        public void should_refuse_when_openalex_cannot_be_reached()
        {
            Mocker.GetMock<IOpenAlexProxy>().Setup(p => p.GetWork(Work)).Throws(new TimeoutException());

            Find().Reason.Should().Be("OpenAlex could not be reached");
        }
    }
}
