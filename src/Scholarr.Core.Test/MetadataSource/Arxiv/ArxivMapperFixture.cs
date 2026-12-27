using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.MetadataSource.Arxiv;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Arxiv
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
                var work = ArxivMapper.MapWork(entry);
                var edition = work.Editions.Value.Single();

                work.ForeignBookId.Should().Be(entry.Id).And.NotContain("v");
                work.Title.Should().NotBeNullOrWhiteSpace().And.NotContain("\n");
                work.ReleaseDate.Should().Be(entry.Published);
                work.WorkType.Should().Be("preprint");
                work.AnyEditionOk.Should().BeTrue();
                work.Genres.Should().NotBeEmpty();
                work.Links.Should().ContainSingle(l => l.Url == "https://arxiv.org/abs/" + entry.Id);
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
            var work = ArxivMapper.MapWork(entry);
            var edition = work.Editions.Value.Single();

            entry.Version.Should().Be(2);
            work.ForeignBookId.Should().Be("2610.02945");
            edition.ForeignEditionId.Should().Be("2610.02945v2");
            work.ReleaseDate.Should().Be(entry.Published);
            edition.ReleaseDate.Should().Be(entry.Updated).And.BeAfter(work.ReleaseDate.Value);
        }

        [Test]
        public void comment_should_go_to_the_version()
        {
            var entry = ArxivProxy.ParseFeed(ArxivProxyFixture.Fixture("search-tao.xml")).Single(e => e.Id == "2610.36207");

            ArxivMapper.MapWork(entry).Editions.Value.Single().Disambiguation.Should().Be("33 pages, 9 figures");
        }
    }
}
