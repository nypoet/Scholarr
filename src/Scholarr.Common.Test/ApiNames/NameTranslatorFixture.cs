using System.Text;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.ApiNames;

namespace Scholarr.Common.Test.ApiNames
{
    [TestFixture]
    public class NameTranslatorFixture
    {
        private static string Json(NameTranslator translator, string json, bool commands = false)
        {
            return Encoding.UTF8.GetString(translator.Json(Encoding.UTF8.GetBytes(json.Replace('\'', '"')), commands)).Replace('"', '\'');
        }

        [Test]
        public void should_translate_an_answer_and_back()
        {
            const string v1 = "{'authorId':3,'author':{'authorName':'Thaier S. Hayajneh','statistics':{'bookCount':96}},'authors':[{'name':'Kohlios'}],'editions':[{'isEbook':true}],'eventType':'bookFileImported','size':1.50,'none':null}";
            const string v2 = "{'researcherId':3,'researcher':{'researcherName':'Thaier S. Hayajneh','statistics':{'workCount':96}},'authors':[{'name':'Kohlios'}],'versions':[{'isEbook':true}],'eventType':'workFileImported','size':1.50,'none':null}";

            Json(NameTranslator.ToV2, v1).Should().Be(v2);
            Json(NameTranslator.ToV1, v2).Should().Be(v1);
        }

        // Text is copied as it is, also when it looks like a name or has escaped characters
        [TestCase("{'title':'authorId'}")]
        [TestCase("{'title':'The author\\u0027s book \\n \\u00e9 \u00e9'}")]
        [TestCase("['author','book']")]
        [TestCase("{'data':{'author':'x'},'Strings':{'Author':'Researcher'}}")]
        [TestCase("{'version':'1.0','quality':{'revision':{'version':2}}}")]
        [TestCase("{'fields':[{'name':'author','value':[1,2]}]}")]
        public void should_leave_everything_else_alone(string json)
        {
            Json(NameTranslator.ToV2, json).Should().Be(json);
            Json(NameTranslator.ToV1, json).Should().Be(json);
        }

        [Test]
        public void v2_should_not_know_the_old_names()
        {
            Json(NameTranslator.ToV1, "{'authorId':3,'BookIds':[1,{'a':2}],'workId':5}").Should().Be("{'bookId':5}");
        }

        [Test]
        public void monitoring_should_get_its_researchers()
        {
            Json(NameTranslator.ToV1, "{'researchers':[{'works':[]}]}").Should().Be("{'authors':[{'books':[]}]}");
        }

        [Test]
        public void a_list_of_series_should_be_plural()
        {
            Json(NameTranslator.ToV2, "{'series':[{'series':{'title':'A'}}]}").Should().Be("{'collections':[{'collection':{'title':'A'}}]}");
            Json(NameTranslator.ToV1, "{'collections':[{'collection':{'title':'A'}}]}").Should().Be("{'series':[{'series':{'title':'A'}}]}");
        }

        [Test]
        public void only_commands_should_have_names_as_values()
        {
            Json(NameTranslator.ToV1, "{'name':'RefreshResearcher','researcherId':3}", true).Should().Be("{'name':'RefreshAuthor','authorId':3}");
            Json(NameTranslator.ToV1, "{'name':'RefreshResearcher'}").Should().Be("{'name':'RefreshResearcher'}");
            Json(NameTranslator.ToV2, "{'taskName':'RefreshAuthor'}", true).Should().Be("{'taskName':'RefreshResearcher'}");
        }

        [TestCase("works.title", "books.title")]
        [TestCase("researcherMetadata.sortName", "authorMetadata.sortName")]
        [TestCase("Works.ForeignWorkId", "Books.ForeignBookId")]
        [TestCase("date", "date")]
        public void should_translate_sort_keys(string v2, string v1)
        {
            NameTranslator.ToV1.SortKey(v2).Should().Be(v1);
            NameTranslator.ToV2.SortKey(v1).Should().Be(v2);
        }

        [Test]
        public void should_name_the_field_an_error_is_about()
        {
            Json(NameTranslator.ToV2, "[{'propertyName':'ForeignAuthorId','errorMessage':'must not be empty'}]")
                .Should().Be("[{'propertyName':'ForeignResearcherId','errorMessage':'must not be empty'}]");
        }

        [TestCase("/work/5/overview", "/book/5/overview")]
        [TestCase("/monitoring", "/bookshelf")]
        [TestCase("/history/researcher", "/history/author")]
        [TestCase("/mediacover/work/5/cover.jpg", "/mediacover/book/5/cover.jpg")]
        [TestCase("/log/file/book.txt", "/log/file/book.txt")]
        [TestCase("/system/status", "/system/status")]
        [TestCase("", "")]
        public void should_translate_addresses(string v2, string v1)
        {
            NameTranslator.ToV1.Route(v2).Should().Be(v1);
            NameTranslator.ToV2.Route(v1).Should().Be(v2);
        }

        [TestCase("/author")]
        [TestCase("/Book/5")]
        [TestCase("/history/author")]
        public void v2_should_not_have_the_old_addresses(string path)
        {
            NameTranslator.ToV1.Route(path).Should().BeNull();
        }

        [Test]
        public void broken_json_should_be_an_error()
        {
            FluentActions.Invoking(() => Json(NameTranslator.ToV1, "{'workId':")).Should().Throw<JsonException>();
        }
    }
}
