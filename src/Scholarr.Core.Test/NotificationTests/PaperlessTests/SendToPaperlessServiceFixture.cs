using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Notifications;
using Scholarr.Core.Notifications.Paperless;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.NotificationTests.PaperlessTests
{
    [TestFixture]
    public class SendToPaperlessServiceFixture : CoreTest<SendToPaperlessService>
    {
        private PaperlessSettings _settings;

        [SetUp]
        public void Setup()
        {
            _settings = new PaperlessSettings { BaseUrl = "http://paperless:8000", ApiKey = "key" };

            Mocker.GetMock<INotificationFactory>().Setup(f => f.Find(3)).Returns(new NotificationDefinition { Id = 3, Settings = _settings });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => ids.Select(id => new Work { Id = id, Title = "Paper " + id }).ToList());

            // Paper 4 has no PDF, paper 5 two files
            GivenFiles(1, "1.pdf");
            GivenFiles(2, "2.PDF");
            GivenFiles(3, "3.pdf");
            GivenFiles(4, "4.epub");
            GivenFiles(5, "5.pdf", "5b.pdf");

            GivenSend("1.pdf").Returns(PaperlessResult.Sent);
            GivenSend("2.PDF").Returns(PaperlessResult.Updated);
            GivenSend("3.pdf").Returns(PaperlessResult.AlreadyThere);
            GivenSend("5.pdf").Returns(PaperlessResult.Sent);
            GivenSend("5b.pdf").Returns(PaperlessResult.Sent);
        }

        private void GivenFiles(int workId, params string[] names)
        {
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(workId)).Returns(names.Select(n => new WorkFile { Path = "/a/" + n }).ToList());
        }

        private Moq.Language.Flow.ISetup<IPaperlessService, PaperlessResult> GivenSend(string name)
        {
            return Mocker.GetMock<IPaperlessService>().Setup(s => s.Send(_settings, 3, It.IsAny<Work>(), It.Is<WorkFile>(f => f.Path == "/a/" + name)));
        }

        private void Send(params int[] workIds)
        {
            Subject.Execute(new SendToPaperlessCommand { NotificationId = 3, WorkIds = workIds.ToList() });
        }

        private void VerifySent(int count)
        {
            Mocker.GetMock<IPaperlessService>().Verify(s => s.Send(_settings, 3, It.IsAny<Work>(), It.IsAny<WorkFile>()), Times.Exactly(count));
        }

        [Test]
        public void should_send_every_pdf_once()
        {
            Send(1, 2, 3, 4, 5, 1);

            VerifySent(5);
            Mocker.GetMock<INotificationStatusService>().Verify(s => s.RecordSuccess(3), Times.Once());
        }

        [Test]
        public void should_send_the_others_when_one_fails()
        {
            GivenSend("1.pdf").Throws(new IOException("The file is gone."));

            this.Invoking(_ => Send(1, 2, 3, 4, 5)).Should().Throw<CommandFailedException>()
                .WithMessage("*: The file is gone. 2 added, 1 updated, 1 already there, 1 not sent, 1 without a PDF. *");

            VerifySent(5);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_stop_when_paperless_cannot_be_reached()
        {
            GivenSend("2.PDF").Throws(new PaperlessException("any"));
            Mocker.GetMock<IPaperlessProxy>().Setup(p => p.GetRights(_settings)).Throws(new PaperlessException("Connection refused"));

            this.Invoking(_ => Send(1, 2, 3)).Should().Throw<CommandFailedException>()
                .WithMessage("Stopped*: Connection refused. 1 added, 0 updated, 0 already there, 1 not sent");

            VerifySent(2);
            Mocker.GetMock<INotificationStatusService>().Verify(s => s.RecordFailure(3, It.IsAny<TimeSpan>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_fail_when_the_connection_was_deleted()
        {
            Assert.Throws<CommandFailedException>(() => Subject.Execute(new SendToPaperlessCommand { NotificationId = 9 }));
        }
    }
}
