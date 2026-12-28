using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.ParserTests
{
    [TestFixture]
    public class ResearcherTitleInfoFixture : CoreTest
    {
        // TODO: Redo this test and parsed info for Works which do have a year association
        [Test]
        [Ignore("Author Don't have year association thus we dont use this currently")]
        public void should_have_year_zero_when_title_doesnt_have_a_year()
        {
            const string title = "Alien Ant Farm - TruAnt [Flac]";

            var result = Parser.Parser.ParseWorkTitle(title).ResearcherTitleInfo;

            result.Year.Should().Be(0);
        }

        [Test]
        [Ignore("Author Don't have year association thus we dont use this currently")]
        public void should_have_same_title_for_title_and_title_without_year_when_title_doesnt_have_a_year()
        {
            const string title = "Alien Ant Farm - TruAnt [Flac]";

            var result = Parser.Parser.ParseWorkTitle(title).ResearcherTitleInfo;

            result.Title.Should().Be(result.TitleWithoutYear);
        }

        [Test]
        [Ignore("Author Don't have year association thus we dont use this currently")]
        public void should_have_year_when_title_has_a_year()
        {
            const string title = "Alien Ant Farm - TruAnt [Flac]";

            var result = Parser.Parser.ParseWorkTitle(title).ResearcherTitleInfo;

            result.Year.Should().Be(2004);
        }

        [Test]
        [Ignore("Author Don't have year association thus we dont use this currently")]
        public void should_have_year_in_title_when_title_has_a_year()
        {
            const string title = "Alien Ant Farm - TruAnt [Flac]";

            var result = Parser.Parser.ParseWorkTitle(title).ResearcherTitleInfo;

            result.Title.Should().Be("House 2004");
        }

        [Test]
        [Ignore("Author Don't have year association thus we dont use this currently")]
        public void should_title_without_year_should_not_contain_year()
        {
            const string title = "Alien Ant Farm - TruAnt [Flac]";

            var result = Parser.Parser.ParseWorkTitle(title).ResearcherTitleInfo;

            result.TitleWithoutYear.Should().Be("House");
        }
    }
}
