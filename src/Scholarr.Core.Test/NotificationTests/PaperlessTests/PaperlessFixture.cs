using System.Collections.Generic;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Notifications;
using Scholarr.Core.Notifications.Paperless;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.NotificationTests.PaperlessTests
{
    [TestFixture]
    public class PaperlessFixture : CoreTest<Notifications.Paperless.Paperless>
    {
        private PaperlessSettings _settings;

        [SetUp]
        public void Setup()
        {
            _settings = new PaperlessSettings { BaseUrl = "http://paperless:8000", ApiKey = "key" };
            Mocker.SetConstant<IPaperlessProxy>(Mocker.Resolve<PaperlessProxy>());
            Subject.Definition = new NotificationDefinition { Id = 1, Settings = _settings };
        }

        private void GivenAnswer(HttpStatusCode code, string content)
        {
            Mocker.GetMock<IHttpClient>().Setup(c => c.Execute(It.IsAny<HttpRequest>())).Returns<HttpRequest>(r =>
            {
                r.AllowAutoRedirect.Should().BeFalse();
                r.Headers.GetSingleValue("Authorization").Should().Be("Token key");

                var response = new HttpResponse(r, new HttpHeader(), content, code);

                return response.HasHttpError ? throw new HttpException(response) : response;
            });
        }

        [TestCase(HttpStatusCode.Unauthorized, "{}", "ApiKey", "Paperless-ngx refused the API token")]
        [TestCase(HttpStatusCode.NotFound, "", "BaseUrl", "Paperless-ngx was not found at this address")]
        [TestCase(HttpStatusCode.NotAcceptable, "{}", "BaseUrl", "This version of Paperless-ngx is too old. Scholarr needs 2.16 or newer")]
        [TestCase(HttpStatusCode.Moved, "", "BaseUrl", "Paperless-ngx is at another address. Copy it from your browser, including http or https")]
        [TestCase(HttpStatusCode.OK, "<html>", "BaseUrl", "The answer isn't from Paperless-ngx. Check the address")]
        public void test_should_explain_what_is_wrong(HttpStatusCode code, string content, string field, string message)
        {
            GivenAnswer(code, content);

            var failure = Subject.Test().Errors.Single();

            failure.PropertyName.Should().Be(field);
            failure.ErrorMessage.Should().Be(message);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void test_should_name_missing_rights()
        {
            GivenAnswer(HttpStatusCode.OK, "{\"permissions\":[\"add_document\",\"view_document\"]}");

            Subject.Test().Errors.Single().ErrorMessage.Should().Contain("add_correspondent").And.NotContain("add_document,");
        }

        private WorkDownloadMessage Imported(params string[] paths)
        {
            return new WorkDownloadMessage
            {
                Work = new Work { Id = 5, Title = "Bluetooth" },
                WorkFiles = paths.Select((p, i) => new WorkFile { Id = i + 1, Path = p }).ToList(),
                OldFiles = new List<WorkFile>()
            };
        }

        [Test]
        public void should_send_only_pdfs()
        {
            Subject.OnReleaseImport(Imported("/a/paper.PDF", "/a/paper.epub"));

            Mocker.GetMock<IPaperlessService>().Verify(s => s.Send(_settings, 1, It.IsAny<Work>(), It.Is<WorkFile>(f => f.Id == 1)), Times.Once());
            Mocker.GetMock<IPaperlessService>().Verify(s => s.Send(_settings, 1, It.IsAny<Work>(), It.Is<WorkFile>(f => f.Id == 2)), Times.Never());
        }

        [TestCase("v3.6.3", true)]
        [TestCase("10.0.0", true)]
        [TestCase("2.20.15", false)]
        [TestCase(null, false)]
        public void should_know_which_paperless_has_versions(string version, bool expected)
        {
            var headers = new HttpHeader();

            if (version != null)
            {
                headers.Set("X-Version", version);
            }

            Mocker.GetMock<IHttpClient>().Setup(c => c.Execute(It.IsAny<HttpRequest>())).Returns<HttpRequest>(r => new HttpResponse(r, headers, "{}"));

            Mocker.Resolve<IPaperlessProxy>().HasVersions(_settings).Should().Be(expected);
        }

        [Test]
        public void should_name_the_paper_in_the_log_when_it_could_not_be_sent()
        {
            Mocker.GetMock<IPaperlessService>().Setup(s => s.Send(_settings, 1, It.IsAny<Work>(), It.IsAny<WorkFile>())).Throws(new PaperlessException("off"));

            Assert.Throws<PaperlessException>(() => Subject.OnReleaseImport(Imported("/a/paper.pdf", "/a/appendix.pdf")));

            // The second one could still work
            Mocker.GetMock<IPaperlessService>().Verify(s => s.Send(_settings, 1, It.IsAny<Work>(), It.IsAny<WorkFile>()), Times.Exactly(2));

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
