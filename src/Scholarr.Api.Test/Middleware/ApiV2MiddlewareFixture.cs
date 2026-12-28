using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NUnit.Framework;
using Scholarr.Http.Middleware;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Middleware
{
    [TestFixture]
    public class ApiV2MiddlewareFixture : TestBase
    {
        private string _seen;

        private async Task<(HttpContext Context, string Answer)> Send(string path, string query = "", string body = null, string answer = "", string type = "application/json; charset=utf-8", string location = null)
        {
            var context = new DefaultHttpContext();
            var sent = new MemoryStream();

            context.Request.Path = path;
            context.Request.QueryString = new QueryString(query);
            context.Response.Body = sent;

            if (body != null)
            {
                context.Request.ContentType = "application/json";
                context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            }

            await new ApiV2Middleware(async c =>
            {
                _seen = c.Request.Path + c.Request.QueryString + await new StreamReader(c.Request.Body).ReadToEndAsync();
                c.Response.ContentType = type;

                if (location != null)
                {
                    c.Response.Headers["Location"] = location;
                }

                await c.Response.WriteAsync(answer);
            }).InvokeAsync(context);

            return (context, Encoding.UTF8.GetString(sent.ToArray()));
        }

        [Test]
        public async Task should_leave_exported_citations_alone()
        {
            var (_, answer) = await Send("/api/v2/work/export", body: "{\"workIds\":[5]}", answer: "[{\"author\":[]}]", type: "application/vnd.citationstyles.csl+json; charset=utf-8");

            _seen.Should().Be("/api/v1/book/export{\"bookIds\":[5]}");
            answer.Should().Be("[{\"author\":[]}]");
        }

        [SetUp]
        public void Setup()
        {
            _seen = null;
        }

        [Test]
        public async Task should_turn_a_v2_request_into_v1_and_its_answer_back()
        {
            var (context, answer) = await Send("/api/v2/monitoring", "?researcherId=3&sortKey=works.title&workIds=1&workIds=2", "{\"workId\":5}", "{\"authorId\":3}");

            _seen.Should().Be("/api/v1/bookshelf?authorId=3&sortKey=books.title&bookIds=1&bookIds=2{\"bookId\":5}");
            answer.Should().Be("{\"researcherId\":3}");
            context.Response.ContentLength.Should().Be(answer.Length);
            context.Request.Path.Value.Should().Be("/api/v2/monitoring", "the log shows what was asked");
        }

        [TestCase("/api/v1/book")]
        [TestCase("/api/v20/book")]
        [TestCase("/signalr/messages")]
        public async Task should_not_touch_anything_but_v2(string path)
        {
            var (_, answer) = await Send(path, "?authorId=3", "{\"bookId\":5}", "{\"authorId\":3}");

            _seen.Should().Be(path + "?authorId=3{\"bookId\":5}");
            answer.Should().Be("{\"authorId\":3}");
        }

        [Test]
        public async Task old_addresses_should_not_exist()
        {
            var (context, _) = await Send("/api/v2/author/3");

            context.Response.StatusCode.Should().Be(404);
            _seen.Should().BeNull();
        }

        [Test]
        public async Task old_parameters_should_be_left_out()
        {
            await Send("/api/v2/work", "?authorId=3&workIds=1");

            _seen.Should().Be("/api/v1/book?bookIds=1");
        }

        [Test]
        public async Task broken_json_should_get_the_usual_error()
        {
            await Send("/api/v2/tag", body: "{\"label\":");

            _seen.Should().Be("/api/v1/tag{\"label\":");
        }

        [Test]
        public async Task files_should_be_sent_as_they_are()
        {
            var (_, answer) = await Send("/api/v2/log/file/scholarr.txt", answer: "{\"authorId\":3}", type: "text/plain");

            answer.Should().Be("{\"authorId\":3}");
        }

        [Test]
        public async Task the_address_of_something_new_should_be_a_v2_address()
        {
            var (context, _) = await Send("/api/v2/researcher", location: "http://localhost/api/v1/author/3");

            context.Response.Headers["Location"].ToString().Should().Be("http://localhost/api/v2/researcher/3");
        }
    }
}
