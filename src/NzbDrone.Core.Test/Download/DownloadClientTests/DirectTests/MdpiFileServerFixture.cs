using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download.Clients.Direct;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.DirectTests
{
    // #77: guessing an MDPI copy's link on MDPI's file server
    [TestFixture]
    public class MdpiFileServerFixture : CoreTest
    {
        private static string File(string name, string number)
        {
            return $"https://mdpi-res.com/d_attachment/{name}/{name}-{number}/article_deploy/{name}-{number}.pdf";
        }

        [Test]
        public void should_try_the_title_then_the_doi_code()
        {
            var source = new MdpiSource { Doi = "10.3390/jsan8030042", Journal = "Journal of Sensor and Actuator Networks" };

            MdpiFileServer.Candidates("https://www.mdpi.com/2224-2708/8/3/42/pdf", source).Should().Equal(
                File("journalofsensorandactuatornetworks", "08-00042"),
                File("jsan", "08-00042"));
        }

        [Test]
        public void should_try_a_name_once_when_title_and_code_agree()
        {
            var source = new MdpiSource { Doi = "10.3390/electronics13091727", Journal = "Electronics" };

            MdpiFileServer.Candidates("https://www.mdpi.com/2079-9292/13/9/1727/pdf?version=1714470654", source)
                .Should().Equal(File("electronics", "13-01727"));
        }

        [Test]
        public void should_read_a_doi_link_with_a_five_digit_article()
        {
            MdpiFileServer.Candidates("https://doi.org/10.3390/ijms241713262", new MdpiSource { Journal = "International Journal of Molecular Sciences" })
                .Should().Equal(File("internationaljournalofmolecularsciences", "24-13262"), File("ijms", "24-13262"));
        }

        [Test]
        public void should_read_a_one_digit_volume_from_a_doi_link()
        {
            MdpiFileServer.Candidates("https://doi.org/10.3390/jsan8030042", new MdpiSource())
                .Should().Equal(File("jsan", "08-00042"));
        }

        // 10120001 is volume 10, issue 12, article 1, or volume 1, issue 1, article 20001
        [Test]
        public void should_try_every_reading_of_the_doi_shortest_article_first()
        {
            MdpiFileServer.Candidates("https://doi.org/10.3390/x10120001", new MdpiSource())
                .Should().Equal(File("x", "10-00001"), File("x", "01-20001"));
        }

        [Test]
        public void should_try_known_names_first()
        {
            MdpiFileServer.Candidates("https://doi.org/10.3390/app10010001", new MdpiSource { Journal = "Applied Sciences" })
                .Should().Equal(File("applsci", "10-00001"), File("appliedsciences", "10-00001"), File("app", "10-00001"));
        }

        [Test]
        public void should_not_take_the_code_from_another_articles_doi()
        {
            var source = new MdpiSource { Doi = "10.3390/fi12100166", Journal = "Future Internet" };

            MdpiFileServer.Candidates("https://www.mdpi.com/1999-5903/17/1/13/pdf", source)
                .Should().Equal(File("futureinternet", "17-00013"));
        }

        [TestCase("https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf")]
        [TestCase("https://doi.org/10.1007/s10916-018-0982-x")]
        [TestCase("https://www.mdpi.com/journal/sensors")]
        public void should_leave_other_links_alone(string url)
        {
            MdpiFileServer.Candidates(url, new MdpiSource { Doi = "10.3390/s16040424", Journal = "Sensors" }).Should().BeEmpty();
        }

        [Test]
        public void should_give_nothing_without_a_name()
        {
            MdpiFileServer.Candidates("https://www.mdpi.com/1424-8220/16/4/424/pdf", new MdpiSource()).Should().BeEmpty();
        }
    }
}
