using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests
{
    // #89: Better BibTeX style keys, given once and never changed
    [TestFixture]
    public class CitekeyFixture : DbTest<CitekeyService, Book>
    {
        private BookRepository _books;

        [SetUp]
        public void Setup()
        {
            _books = Mocker.Resolve<BookRepository>();
            Mocker.SetConstant<IBookRepository>(_books);
            Mocker.SetConstant<IWorkAuthorRepository>(Mocker.Resolve<WorkAuthorRepository>());
        }

        private static Book Work(string id, string title = "Analysis I", string author = "Terence Tao", int year = 2022)
        {
            return new Book
            {
                AuthorMetadataId = 1,
                ForeignBookId = id,
                TitleSlug = id,
                Title = title,
                CleanTitle = id,
                ReleaseDate = new DateTime(year, 5, 1),
                WorkAuthors = author == null ? null : new List<WorkAuthor> { new () { Position = 1, Name = author } }
            };
        }

        private void Insert(params Book[] books) => Subject.SaveWithKeys(books.ToList(), () => _books.InsertMany(books));

        private string[] Stored() => _books.All().OrderBy(b => b.Id).Select(b => b.Citekey).ToArray();

        [TestCase("Griggs", "Healthcare Blockchain System Using Smart Contracts", 2018, "griggsHealthcareBlockchainSystem2018")]
        [TestCase("Devlin", "BERT: Pre-training of Deep Bidirectional Transformers", 2019, "devlinBERTPretrainingDeep2019")]
        [TestCase("van Beethoven", "The structure of the correlations", 2019, "vanbeethovenStructureCorrelations2019")]
        [TestCase("Rémillard-Søby", "Étude sur l’état", 2020, "remillardsobyEtudeSurLetat2020")]
        [TestCase("Tao", "Continuous Functions on $${{\\textbf{R}}}$$ and <i>beyond</i> 3D", 2022, "taoContinuousFunctions3D2022")]
        [TestCase("Громов", "Metric structures", null, "MetricStructures")]
        [TestCase("Громов", "О метриках", null, "")]
        public void should_build_key(string lastName, string title, int? year, string expected)
        {
            Citekey.For(lastName, title, year).Should().Be(expected);
        }

        [Test]
        public void clashing_keys_should_get_the_first_free_letter()
        {
            Insert(Work("W1"), Work("W2"));
            Insert(Work("W3", "ANALYSIS I"));

            Stored().Should().Equal("taoAnalysisI2022", "taoAnalysisI2022a", "taoANALYSISI2022b");
        }

        [Test]
        public void letters_should_continue_after_z()
        {
            var taken = new HashSet<string>();

            for (var i = 0; i < 28; i++)
            {
                taken.Add(Citekey.Unique("k", taken));
            }

            taken.Should().Contain("kz").And.Contain("kaa");
        }

        [Test]
        public void key_should_not_change_with_the_works_metadata_or_when_another_work_goes()
        {
            Insert(Work("W1"), Work("W2"));
            _books.Delete(_books.FindById("W1"));

            var work = _books.FindById("W2");
            work.UseMetadataFrom(Work("W2", "A corrected title", "Someone Else", 2023));
            Subject.SaveWithKeys(new List<Book> { work }, () => _books.Update(work));

            Stored().Should().Equal("taoAnalysisI2022a");
        }

        [Test]
        public void a_copy_read_before_the_key_was_given_should_not_clear_it()
        {
            Insert(Work("W1"));

            var stale = _books.FindById("W1");
            stale.Citekey = null;
            Subject.SaveWithKeys(new List<Book> { stale }, () => _books.Update(stale));

            Stored().Should().Equal("taoAnalysisI2022");
        }

        [Test]
        public void works_should_wait_for_their_authors()
        {
            Insert(Work("W1", author: null));
            Stored().Should().Equal((string)null);

            var work = _books.FindById("W1");
            work.UseMetadataFrom(Work("W1"));
            Subject.SaveWithKeys(new List<Book> { work }, () => _books.Update(work));

            Stored().Should().Equal("taoAnalysisI2022");
        }

        [Test]
        public void a_name_and_title_without_latin_letters_or_year_should_use_the_openalex_id()
        {
            var work = Work("W9", "О метриках", "Михаил Громов");
            work.ReleaseDate = null;
            Insert(work);

            Stored().Should().Equal("W9");
        }

        [Test]
        public void existing_works_should_get_keys_at_startup_in_the_order_they_were_added()
        {
            var works = new List<Book> { Work("W1"), Work("W2"), Work("W3", author: null) };
            _books.InsertMany(works);
            Mocker.Resolve<IWorkAuthorRepository>().Save(works);

            Subject.Handle(new ApplicationStartedEvent());

            Stored().Should().Equal("taoAnalysisI2022", "taoAnalysisI2022a", null);
        }
    }
}
