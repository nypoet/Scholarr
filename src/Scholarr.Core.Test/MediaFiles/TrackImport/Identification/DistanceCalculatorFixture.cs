using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles.WorkImport.Identification
{
    [TestFixture]
    public class DistanceCalculatorFixture : TestBase
    {
        [Test]
        public void should_reverse_single_reversed_researcher()
        {
            var input = new List<string> { "Last, First" };
            var researchers = DistanceCalculator.GetAuthorVariants(input);

            researchers.Should().Contain("First Last");
        }

        [Test]
        public void should_reverse_two_reversed_researcher()
        {
            var input = new List<string>
            {
                "Last, First",
                "Last2, First2"
            };

            var researchers = DistanceCalculator.GetAuthorVariants(input);

            researchers.Should().HaveCount(4);
            researchers.Should().Contain("First Last");
            researchers.Should().Contain("First2 Last2");
            researchers.Should().Contain("Last, First");
            researchers.Should().Contain("Last2, First2");
        }

        [Test]
        public void should_not_reverse_single_researcher()
        {
            var input = new List<string> { "First Last" };
            var researchers = DistanceCalculator.GetAuthorVariants(input);

            researchers.Should().HaveCount(1);
            researchers.Should().Contain("First Last");
        }

        [TestCase("First1 Last1, First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1; First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1 & First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1 / First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1 and First2 Last2", "First1 Last1", "First2 Last2")]
        public void should_split_concatenated_researcher(string inputString, string first, string second)
        {
            var input = new List<string> { inputString };
            var researchers = DistanceCalculator.GetAuthorVariants(input);

            researchers.Should().Contain(inputString);
            researchers.Should().Contain(first);
            researchers.Should().Contain(second);
            researchers.Should().HaveCount(3);
        }

        [Test]
        public void should_split_concatenated_with_trailing_and()
        {
            var inputString = "First Last, First2 Last2 & First3 Last3";
            var input = new List<string> { inputString };
            var researchers = DistanceCalculator.GetAuthorVariants(input);

            researchers.Should().Contain(inputString);
            researchers.Should().Contain("First Last");
            researchers.Should().Contain("First2 Last2");
            researchers.Should().Contain("First3 Last3");
            researchers.Should().HaveCount(4);
        }

        [Test]
        public void should_not_split_if_multiple_input()
        {
            var input = new List<string>
            {
                "First Last",
                "Second Third, Fourth Fifth"
            };

            var researchers = DistanceCalculator.GetAuthorVariants(input);

            researchers.Should().HaveCount(2);
            researchers.Should().Contain("First Last");
            researchers.Should().Contain("Second Third, Fourth Fifth");
        }
    }
}
