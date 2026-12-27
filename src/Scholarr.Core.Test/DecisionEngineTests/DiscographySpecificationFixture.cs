using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class DiscographySpecificationFixture : CoreTest<DiscographySpecification>
    {
        private RemoteWork _remoteWork;

        [SetUp]
        public void Setup()
        {
            var researcher = Builder<Researcher>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteWork = new RemoteWork
            {
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    Discography = true
                },
                Works = Builder<Work>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.ReleaseDate = DateTime.UtcNow.AddDays(-8))
                                           .With(s => s.ResearcherId = researcher.Id)
                                           .BuildList(),
                Researcher = researcher,
                Release = new ReleaseInfo
                {
                    Title = "Author.Discography.1978.2005.FLAC-RlsGrp"
                }
            };

            Mocker.GetMock<IWorkService>().Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), false))
                                             .Returns(new List<Work>());
        }

        [Test]
        public void should_return_true_if_is_not_a_discography()
        {
            _remoteWork.ParsedWorkInfo.Discography = false;
            _remoteWork.Works.Last().ReleaseDate = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_works_have_released()
        {
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_work_has_not_released()
        {
            _remoteWork.Works.Last().ReleaseDate = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_an_work_does_not_have_an_release_date()
        {
            _remoteWork.Works.Last().ReleaseDate = null;
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }
    }
}
