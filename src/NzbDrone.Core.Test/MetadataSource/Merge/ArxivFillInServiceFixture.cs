using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Arxiv;
using NzbDrone.Core.MetadataSource.Merge;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Merge
{
    [TestFixture]
    public class ArxivFillInServiceFixture : CoreTest<ArxivFillInService>
    {
        private List<Book> _books;
        private List<Edition> _editions;
        private List<ProviderRecord> _saved;
        private List<ProviderRecord> _upserted;
        private List<List<string>> _asked;

        // 150 works with an arXiv copy, then one without; arXiv does not know the last ID
        [SetUp]
        public void Setup()
        {
            _books = Enumerable.Range(1, 151).Select(i => new Book
            {
                Id = i,
                WorkType = "article",
                Links = i == 151 ? new List<Links>() : new List<Links> { new Links { Url = $"https://arxiv.org/abs/2601.{i:D5}", Name = "arXiv" } }
            }).ToList();
            _editions = _books.Select(b => new Edition { BookId = b.Id, Monitored = true, Overview = string.Empty }).ToList();
            _saved = new List<ProviderRecord>();
            _upserted = new List<ProviderRecord>();
            _asked = new List<List<string>>();

            Mocker.GetMock<IBookService>().Setup(s => s.GetBooksByAuthor(7)).Returns(_books);
            Mocker.GetMock<IEditionService>().Setup(s => s.GetEditionsByBook(It.IsAny<IEnumerable<int>>())).Returns(_editions);
            Mocker.GetMock<IProviderRecordRepository>()
                .Setup(s => s.Find(MetadataMerger.Arxiv, It.IsAny<IEnumerable<string>>()))
                .Returns((string p, IEnumerable<string> ids) => _saved.Where(r => ids.Contains(r.Identifier)).ToList());
            Mocker.GetMock<IProviderRecordRepository>()
                .Setup(s => s.Upsert(It.IsAny<ProviderRecord>()))
                .Callback<ProviderRecord>(r => _upserted.Add(r));
            Mocker.GetMock<IArxivProxy>()
                .Setup(s => s.GetEntries(It.IsAny<IEnumerable<string>>()))
                .Callback<IEnumerable<string>>(ids => _asked.Add(ids.ToList()))
                .Returns((IEnumerable<string> ids) => ids.Where(id => id != "2601.00150")
                    .Select(id => new ArxivEntry { Id = id, Version = 1, Summary = "Abstract of " + id, Comment = "5 pages" }).ToList());
        }

        private void Execute() => Subject.Execute(new FillInFromArxivCommand(7));

        [Test]
        public void should_ask_in_batches_of_100_and_fill_in()
        {
            Execute();

            _asked.Select(a => a.Count).Should().Equal(100, 50);
            _editions[0].Overview.Should().Be("Abstract of 2601.00001");
            _editions[0].Disambiguation.Should().Be("5 pages");
            _books[0].MetadataSources.Should().Contain("overview", "arXiv");
            Mocker.GetMock<IBookService>().Verify(s => s.UpdateMany(It.Is<List<Book>>(l => l.Count == 149)));
        }

        [Test]
        public void should_save_answers_including_not_found()
        {
            Execute();

            _upserted.Should().HaveCount(150).And.OnlyContain(r => r.Provider == "arXiv" && r.Checked > DateTime.UtcNow.AddMinutes(-1));
            _upserted.Single(r => r.Identifier == "2601.00150").Found.Should().BeFalse();
            _upserted.Single(r => r.Identifier == "2601.00001").Should().Match<ProviderRecord>(r => r.Found && r.WorkType == null && r.Publisher == null);
        }

        [Test]
        public void should_not_ask_again_until_a_saved_answer_is_old()
        {
            _saved.AddRange(Enumerable.Range(1, 150).Select(i => new ProviderRecord { Provider = "arXiv", Identifier = $"2601.{i:D5}", Found = true, Checked = DateTime.UtcNow.AddDays(-179) }));
            _saved[149].Found = false;
            _saved[149].Checked = DateTime.UtcNow.AddDays(-31);

            Execute();

            _asked.Should().ContainSingle().Which.Should().Equal("2601.00150");
        }

        [Test]
        public void should_stop_when_arxiv_is_paused()
        {
            Mocker.GetMock<IArxivProxy>().Setup(s => s.GetEntries(It.IsAny<IEnumerable<string>>())).Throws(new MetadataProviderException("arXiv is paused"));

            Execute();

            Mocker.GetMock<IArxivProxy>().Verify(s => s.GetEntries(It.IsAny<IEnumerable<string>>()), Times.Once());
            _upserted.Should().BeEmpty();
        }

        [Test]
        public void should_queue_a_fill_in_after_each_refresh()
        {
            Subject.Handle(new AuthorRefreshCompleteEvent(new Author { Id = 7 }));

            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.Is<FillInFromArxivCommand>(c => c.AuthorId == 7), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()));
        }
    }
}
