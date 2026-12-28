using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class ResearcherEditedServiceFixture : CoreTest<ResearcherEditedService>
    {
        [TestCase(ListWorksTypes.Added, ListWorksTypes.All, 1)]
        [TestCase(ListWorksTypes.All, ListWorksTypes.Added, 0)]
        [TestCase(ListWorksTypes.All, ListWorksTypes.All, 0)]
        public void should_refresh_when_all_works_are_wanted_again(ListWorksTypes before, ListWorksTypes after, int refreshes)
        {
            Subject.Handle(new ResearcherEditedEvent(new Researcher { Id = 1, ListWorks = after }, new Researcher { Id = 1, ListWorks = before }));

            Mocker.GetMock<IManageCommandQueue>()
                .Verify(q => q.Push(It.Is<RefreshResearcherCommand>(c => c.ResearcherId == 1), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Exactly(refreshes));
        }
    }
}
