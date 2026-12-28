using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Notifications;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.NotificationTests
{
    // Deleting a researcher sends one message, not one for each work as well (#145)
    [TestFixture]
    public class DeleteNotificationFixture : CoreTest<NotificationService>
    {
        private Mock<INotification> _notification;
        private Researcher _researcher;
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _researcher = new Researcher { Id = 1, Metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh" }, Tags = new HashSet<int>() };
            _work = new Work { Id = 2, Title = "Paper", Researcher = _researcher };

            _notification = new Mock<INotification>();
            _notification.SetupGet(s => s.Definition).Returns(new NotificationDefinition { Id = 3, Name = "Test", Tags = new HashSet<int>() });

            Mocker.GetMock<INotificationFactory>().Setup(s => s.OnWorkDeleteEnabled(It.IsAny<bool>())).Returns(new List<INotification> { _notification.Object });
            Mocker.GetMock<INotificationFactory>().Setup(s => s.OnResearcherDeleteEnabled(It.IsAny<bool>())).Returns(new List<INotification> { _notification.Object });
        }

        [Test]
        public void should_tell_about_a_deleted_work()
        {
            Subject.Handle(new WorkDeletedEvent(_work, true, false));

            _notification.Verify(s => s.OnWorkDelete(It.IsAny<WorkDeleteMessage>()), Times.Once());
        }

        [Test]
        public void should_not_tell_about_each_work_of_a_deleted_researcher()
        {
            Subject.Handle(new ResearcherDeletedEvent(_researcher, true, false));
            Subject.Handle(new WorkDeletedEvent(_work, false, false, true));

            _notification.Verify(s => s.OnResearcherDelete(It.IsAny<ResearcherDeleteMessage>()), Times.Once());
            _notification.Verify(s => s.OnWorkDelete(It.IsAny<WorkDeleteMessage>()), Times.Never());
        }
    }

    [TestFixture]
    public class DeletedWorkEventFixture : CoreTest<WorkService>
    {
        [TestCase(true)]
        [TestCase(false)]
        public void should_say_whether_the_researcher_was_deleted(bool withResearcher)
        {
            var works = new List<Work> { new () { Id = 1 }, new () { Id = 2 } };
            var researcher = new Researcher { Id = 1, ResearcherMetadataId = 4 };
            Mocker.GetMock<IWorkRepository>().Setup(s => s.GetWorksByResearcherMetadataId(4)).Returns(works);
            Mocker.GetMock<IWorkRepository>().Setup(s => s.GetWorks(1)).Returns(works);

            if (withResearcher)
            {
                Subject.Handle(new ResearcherDeletedEvent(researcher, true, false));
            }
            else
            {
                Subject.DeleteMany(works.ToList());
            }

            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<WorkDeletedEvent>(e => e.WithResearcher == withResearcher)), Times.Exactly(2));
        }
    }
}
