using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books.Citations;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class BibtexWriterFixture
    {
        private static CslItem Item(string type = "article-journal")
        {
            return new CslItem
            {
                Id = "lonzettaSecurityVulnerabilitiesBluetooth2018",
                Type = type,
                Title = "Security in IoT",
                Author = new List<CslName> { new () { Family = "Lonzetta", Given = "Angela M." }, new () { Family = "van der Berg", Given = "Ludwig" } },
                Issued = new CslDate { DateParts = new List<List<int>> { new () { 2018, 7, 19 } } },
                ContainerTitle = "Journal of Sensors",
                Volume = "7",
                Issue = "3",
                Page = "28-35",
                Doi = "10.3390/jsan7030028"
            };
        }

        private static string Write(CslItem item)
        {
            return BibtexWriter.Write(new[] { item });
        }

        [Test]
        public void should_write_a_journal_paper()
        {
            Write(Item()).Should().Be(
                "@article{lonzettaSecurityVulnerabilitiesBluetooth2018,\n" +
                "  title = {{Security in IoT}},\n" +
                "  author = {Lonzetta, Angela M. and van der Berg, Ludwig},\n" +
                "  year = {2018},\n" +
                "  month = jul,\n" +
                "  journal = {Journal of Sensors},\n" +
                "  volume = {7},\n" +
                "  number = {3},\n" +
                "  pages = {28--35},\n" +
                "  doi = {10.3390/jsan7030028},\n" +
                "}\n");
        }

        [TestCase("paper-conference", "@inproceedings{", "booktitle = {{Journal of Sensors}},")]
        [TestCase("chapter", "@incollection{", "booktitle = {{Journal of Sensors}},")]
        [TestCase("book", "@book{", "journal = {Journal of Sensors},")]
        [TestCase("thesis", "@phdthesis{", "journal = {Journal of Sensors},")]
        [TestCase("report", "@techreport{", "journal = {Journal of Sensors},")]
        [TestCase("article", "@misc{", "journal = {Journal of Sensors},")]
        [TestCase("document", "@misc{", "journal = {Journal of Sensors},")]
        public void should_pick_the_entry_type(string type, string start, string container)
        {
            Write(Item(type)).Should().StartWith(start).And.Contain(container);
        }

        [TestCase("R&D at 5%", @"R\&D at 5\%")]
        [TestCase("a_b #1 {x}", @"a\_b \#1 \{x\}")]
        [TestCase("The $T(b)$ theorem", "The $T(b)$ theorem")]
        [TestCase("$$U^6$$ norm", "$U^6$ norm")]
        [TestCase("costs $5", @"costs \$5")]
        [TestCase("<i>E. coli</i> and H<sub>2</sub>O", @"\emph{E. coli} and H\textsubscript{2}O")]
        [TestCase("a <b>bold", @"a \textbf{bold}")]
        [TestCase("a~b^c", @"a\textasciitilde{}b\textasciicircum{}c")]
        public void should_escape_text_and_keep_formulas(string title, string expected)
        {
            var item = Item();
            item.Title = title;

            Write(item).Should().Contain("title = {{" + expected + "}},");
        }

        [Test]
        public void should_write_an_arxiv_preprint()
        {
            var item = Item("article");
            item.ContainerTitle = null;
            item.Publisher = "arXiv";
            item.Note = "arXiv:2511.02864";

            Write(item).Should().Contain("eprint = {2511.02864},").And.Contain("archiveprefix = {arXiv},").And.Contain("publisher = {arXiv},").And.NotContain("journal");
        }

        [Test]
        public void should_keep_a_group_and_a_suffix()
        {
            var item = Item();
            item.Author = new List<CslName> { new () { Literal = "LIGO Collaboration" }, new () { Family = "Smith", Given = "John", Suffix = "Jr." } };

            Write(item).Should().Contain("author = {{LIGO Collaboration} and Smith, Jr., John},");
        }

        [Test]
        public void should_leave_out_what_is_missing()
        {
            Write(new CslItem { Id = "W6", Type = "document", Title = "Another" }).Should().Be("@misc{W6,\n  title = {{Another}},\n}\n");
        }
    }
}
