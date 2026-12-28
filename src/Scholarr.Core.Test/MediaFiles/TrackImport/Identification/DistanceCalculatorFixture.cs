using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Parser.Model;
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

        [TestCase("Modeling and optimization of the lightweight HIGHT block cipher design with FPGA implementation", "Secure Authentication for Remote Patient Monitoring with Wireless Medical Sensor Networks", false)]
        [TestCase("Modeling and optimization of the lightweight HIGHT block cipher design with FPGA implementation", "Optimization and modeling of FPGA implementation of the HIGHT cipher", false)]
        [TestCase("MalScore", "MalScore: A Quality Assessment Framework for Visual Malware Datasets", true)]
        [TestCase("WiFi CSI-Driven Biometric Authentication", "Wifi CSI–driven biometric authentication", true)]
        [TestCase("", "Security and Privacy Issues with IoT in Healthcare", false)]
        public void should_tell_whether_titles_agree(string file, string work, bool expected)
        {
            DistanceCalculator.TitlesAgree(file, work).Should().Be(expected);
        }

        [TestCase("Modeling and optimization of the lightweight HIGHT block cipher design", null, false)]
        [TestCase("Modeling and optimization of the lightweight HIGHT block cipher design", "10.1109/jsen.2016.1", true)]
        [TestCase("Secure Authentication for Remote Patient Monitoring with Wireless Medical Sensor Networks", null, true)]
        public void a_pdf_should_not_match_another_paper_by_the_same_author(string title, string doi, bool accepted)
        {
            var metadata = new ResearcherMetadata { Name = "Thaier Hayajneh" };
            var work = new Work { ResearcherMetadata = metadata, Doi = "10.1109/JSEN.2016.1" };
            var version = new WorkVersion { Title = "Secure Authentication for Remote Patient Monitoring with Wireless Medical Sensor Networks", Work = work };
            var file = new LocalWork
            {
                Path = "/library/paper.pdf",
                FileTrackInfo = new ParsedTrackInfo { WorkTitle = title, Doi = doi, Authors = new List<string> { "Thaier Hayajneh" } }
            };

            (DistanceCalculator.WorkDistance(new List<LocalWork> { file }, version).NormalizedDistance() <= 0.2).Should().Be(accepted);
        }
    }
}
