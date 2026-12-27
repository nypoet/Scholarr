using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class UpdateCleanTitleForResearcherFixture : CoreTest<UpdateCleanTitleForResearcher>
    {
        [Test]
        public void should_update_clean_title()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .With(s => s.Name = "Full Name")
                                        .With(s => s.CleanName = "unclean")
                                        .Build();

            Mocker.GetMock<IResearcherRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { researcher });

            Subject.Clean();

            Mocker.GetMock<IResearcherRepository>()
                .Verify(v => v.Update(It.Is<Researcher>(s => s.CleanName == "fullname")), Times.Once());
        }

        [Test]
        public void should_not_update_unchanged_title()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .With(s => s.Name = "Full Name")
                                        .With(s => s.CleanName = "fullname")
                                        .Build();

            Mocker.GetMock<IResearcherRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { researcher });

            Subject.Clean();

            Mocker.GetMock<IResearcherRepository>()
                .Verify(v => v.Update(It.Is<Researcher>(s => s.CleanName == "fullname")), Times.Never());
        }
    }
}
