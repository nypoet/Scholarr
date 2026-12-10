using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.Arxiv;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Arxiv
{
    [TestFixture]
    public class ArxivMapperFixture : CoreTest
    {
        [TestCase("search-bengio.xml")]
        [TestCase("search-doudna.xml")]
        [TestCase("search-tao.xml")]
        public void should_map_every_recorded_entry(string fixture)
        {
            foreach (var entry in ArxivProxy.ParseFeed(ArxivProxyFixture.Fixture(fixture)))
            {
                var book = ArxivMapper.MapBook(entry);
                var edition = book.Editions.Value.Single();

                book.ForeignBookId.Should().Be(entry.Id).And.NotContain("v");
                book.Title.Should().NotBeNullOrWhiteSpace().And.NotContain("\n");
                book.ReleaseDate.Should().Be(entry.Published);
                book.WorkType.Should().Be("preprint");
                book.AnyEditionOk.Should().BeTrue();
                book.Genres.Should().NotBeEmpty();
                book.Links.Should().ContainSingle(l => l.Url == "https://arxiv.org/abs/" + entry.Id);
                edition.ForeignEditionId.Should().Be($"{entry.Id}v{entry.Version}");
                edition.Overview.Should().NotBeNullOrWhiteSpace();
                edition.Publisher.Should().Be("arXiv");
                edition.Monitored.Should().BeTrue();
            }
        }

        [Test]
        public void later_version_should_keep_the_work_id_and_date_and_carry_its_own()
        {
            var entry = ArxivProxy.ParseFeed(ArxivProxyFixture.Fixture("search-tao.xml")).Single(e => e.Id == "2610.02945");
            var book = ArxivMapper.MapBook(entry);
            var edition = book.Editions.Value.Single();

            entry.Version.Should().Be(2);
            book.ForeignBookId.Should().Be("2610.02945");
            edition.ForeignEditionId.Should().Be("2610.02945v2");
            book.ReleaseDate.Should().Be(entry.Published);
            edition.ReleaseDate.Should().Be(entry.Updated).And.BeAfter(book.ReleaseDate.Value);
        }

        [Test]
        public void comment_should_go_to_the_edition()
        {
            var entry = ArxivProxy.ParseFeed(ArxivProxyFixture.Fixture("search-tao.xml")).Single(e => e.Id == "2610.36207");

            ArxivMapper.MapBook(entry).Editions.Value.Single().Disambiguation.Should().Be("33 pages, 9 figures");
        }
    }
}
