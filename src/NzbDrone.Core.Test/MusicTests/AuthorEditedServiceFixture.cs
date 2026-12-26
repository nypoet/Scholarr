using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Commands;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests
{
    [TestFixture]
    public class AuthorEditedServiceFixture : CoreTest<AuthorEditedService>
    {
        [TestCase(ListWorksTypes.Added, ListWorksTypes.All, 1)]
        [TestCase(ListWorksTypes.All, ListWorksTypes.Added, 0)]
        [TestCase(ListWorksTypes.All, ListWorksTypes.All, 0)]
        public void should_refresh_when_all_works_are_wanted_again(ListWorksTypes before, ListWorksTypes after, int refreshes)
        {
            Subject.Handle(new AuthorEditedEvent(new Author { Id = 1, ListWorks = after }, new Author { Id = 1, ListWorks = before }));

            Mocker.GetMock<IManageCommandQueue>()
                .Verify(q => q.Push(It.Is<RefreshAuthorCommand>(c => c.AuthorId == 1), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Exactly(refreshes));
        }
    }
}
