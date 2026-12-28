using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.WorkImport
{
    [TestFixture]
    public class SharedAuthorFixture : CoreTest<SharedAuthorService>
    {
        // The search files a paper under its first author
        private static ImportDecision<LocalWork> File(string paper, params string[] authors)
        {
            var metadata = new ResearcherMetadata { ForeignResearcherId = authors[0], Name = authors[0] };
            var researcher = new Researcher { Metadata = metadata, QualityProfileId = 3 };

            return new ImportDecision<LocalWork>(new LocalWork
            {
                Researcher = researcher,
                Work = new Work
                {
                    ForeignWorkId = paper,
                    Title = "Paper " + paper,
                    Researcher = researcher,
                    ResearcherMetadata = metadata,
                    WorkAuthors = authors.Select((a, i) => new WorkAuthor { Position = i + 1, Name = a, ForeignResearcherId = a }).ToList()
                }
            });
        }

        private List<string> FiledUnder(params ImportDecision<LocalWork>[] files)
        {
            Subject.FileUnderSharedAuthors(files.ToList());

            return files.Select(f => f.Approved ? f.Item.Researcher.ForeignResearcherId : null).ToList();
        }

        [Test]
        public void should_file_papers_under_the_author_they_share()
        {
            var files = new[] { File("1", "Papa", "Hayajneh"), File("2", "Mohd", "Hayajneh"), File("3", "Mohd", "Yousef", "Hayajneh") };

            FiledUnder(files).Should().OnlyContain(r => r == "Hayajneh");

            var file = files[0].Item;
            file.Work.Researcher.Value.Should().BeSameAs(file.Researcher);
            file.Work.ResearcherMetadata.Value.Name.Should().Be("Hayajneh");
            file.Researcher.QualityProfileId.Should().Be(3);
        }

        [Test]
        public void should_find_each_group_of_papers()
        {
            FiledUnder(File("1", "A", "X"), File("2", "B", "X"), File("3", "C", "X"), File("4", "D", "Y"), File("5", "E", "Y"))
                .Should().Equal("X", "X", "X", "Y", "Y");
        }

        [Test]
        public void should_prefer_the_author_listed_first_on_a_tie()
        {
            FiledUnder(File("1", "X", "Y"), File("2", "X", "Y")).Should().Equal("X", "X");
            FiledUnder(File("1", "A", "Y", "X"), File("2", "B", "Y", "X")).Should().Equal("Y", "Y");
        }

        [Test]
        public void should_leave_a_paper_that_shares_no_author()
        {
            FiledUnder(File("1", "A", "X"), File("2", "B", "X"), File("3", "C", "D")).Should().Equal("X", "X", null);
        }

        [Test]
        public void two_files_of_one_paper_should_not_share_an_author()
        {
            FiledUnder(File("1", "A", "X"), File("1", "A", "X")).Should().Equal(null, null);
        }

        [Test]
        public void an_author_nobody_could_identify_should_not_be_shared()
        {
            var files = new[] { File("1", "A", "X"), File("2", "B", "X") };
            files.ToList().ForEach(f => f.Item.Work.WorkAuthors.Value[1].ForeignResearcherId = null);

            FiledUnder(files).Should().Equal(null, null);
        }

        [Test]
        public void should_leave_papers_of_researchers_in_the_library_as_they_are()
        {
            Mocker.GetMock<IResearcherService>().Setup(s => s.FindById("Tao")).Returns(new Researcher { Id = 1 });

            var known = File("4", "A", "X");
            known.Item.Work.Id = 9;

            FiledUnder(File("1", "Tao", "X"), File("2", "B", "X"), File("3", "C", "X"), known).Should().Equal("Tao", "X", "X", "A");
        }

        [Test]
        public void should_add_only_the_chosen_researchers()
        {
            Mocker.GetMock<IResearcherService>().Setup(s => s.FindById("Tao")).Returns(new Researcher { Id = 1 });

            var known = File("6", "Tao");
            known.Item.Work.Id = 9;
            var files = new List<ImportDecision<LocalWork>> { File("1", "A", "X"), File("2", "B", "X"), File("3", "Y"), File("4", "C", "Y"), File("5", "Tao"), known };

            Subject.FileUnderSharedAuthors(files, new List<string> { "Y" });

            files.Select(f => f.Approved).Should().Equal(false, false, true, true, false, true);
        }

        [Test]
        public void should_say_who_would_be_added()
        {
            Mocker.GetMock<IResearcherService>().Setup(s => s.FindById("Tao")).Returns(new Researcher { Id = 1 });

            var known = File("6", "Tao");
            known.Item.Work.Id = 9;
            var refused = File("7", "A", "X");
            refused.Reject(new Rejection("No"));

            Subject.LastPreview.Researchers.Should().BeEmpty();
            Subject.Preview(new List<ImportDecision<LocalWork>> { File("5", "Tao"), File("2", "B", "X"), File("1", "A", "X"), File("1", "A", "X"), File("3", "C"), known, refused });

            var found = Subject.LastPreview;
            found.Researchers.Select(r => (r.ForeignResearcherId, r.InLibrary, r.Titles.Count)).Should().Equal(("X", false, 2), ("Tao", true, 1));
            found.Researchers[0].Titles.Should().Equal("Paper 1", "Paper 2");
            found.Researchers[0].FileCount.Should().Be(3);
            found.KnownFiles.Should().Be(1);
            found.LeftFiles.Should().Be(2);
        }

        [Test]
        public void should_leave_refused_files_out()
        {
            var refused = File("1", "A", "X");
            refused.Reject(new Rejection("No"));

            FiledUnder(refused, File("2", "B", "X")).Should().Equal(null, null);
            refused.Rejections.Should().HaveCount(1);
        }
    }
}
