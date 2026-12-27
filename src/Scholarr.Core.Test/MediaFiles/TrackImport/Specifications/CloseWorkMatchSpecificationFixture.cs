using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Download;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.MediaFiles.WorkImport.Specifications;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.TrackImport.Specifications
{
    [TestFixture]
    public class CloseWorkMatchSpecificationFixture : CoreTest<CloseWorkMatchSpecification>
    {
        private LocalWorkVersion _workVersion;

        [SetUp]
        public void Setup()
        {
            // A PDF whose own metadata names nothing like the work: the worst distance
            var distance = new Distance();
            distance.Add("book", 1.0);

            _workVersion = new LocalWorkVersion(new List<LocalWork>())
            {
                WorkVersion = new WorkVersion { Id = 2 },
                Distance = distance,
                NewDownload = true
            };
        }

        [Test]
        public void should_reject_a_poor_match()
        {
            Subject.IsSatisfiedBy(_workVersion, null).Accepted.Should().BeFalse();
        }

        // #64: the Direct client fetched this exact copy
        [Test]
        public void should_accept_the_version_the_download_names()
        {
            Subject.IsSatisfiedBy(_workVersion, new DownloadClientItem { EditionId = 2 }).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_still_reject_when_the_download_names_another_version()
        {
            Subject.IsSatisfiedBy(_workVersion, new DownloadClientItem { EditionId = 3 }).Accepted.Should().BeFalse();
        }
    }
}
