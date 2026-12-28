using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.Arxiv;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Merge
{
    [TestFixture]
    public class ArxivFillInServiceFixture : CoreTest<ArxivFillInService>
    {
        private List<Work> _works;
        private List<WorkVersion> _workVersions;
        private List<ProviderRecord> _saved;
        private List<ProviderRecord> _upserted;
        private List<List<string>> _asked;

        // 150 works with an arXiv copy, then one without; arXiv does not know the last ID
        [SetUp]
        public void Setup()
        {
            _works = Enumerable.Range(1, 151).Select(i => new Work
            {
                Id = i,
                WorkType = "article",
                ArxivId = i == 151 ? null : $"2601.{i:D5}"
            }).ToList();
            _workVersions = _works.Select(b => new WorkVersion { WorkId = b.Id, Monitored = true, Overview = string.Empty }).ToList();
            _saved = new List<ProviderRecord>();
            _upserted = new List<ProviderRecord>();
            _asked = new List<List<string>>();

            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByResearcher(7)).Returns(_works);
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(It.IsAny<IEnumerable<int>>())).Returns(_workVersions);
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
            _workVersions[0].Overview.Should().Be("Abstract of 2601.00001");
            _workVersions[0].Disambiguation.Should().Be("5 pages");
            _works[0].MetadataSources.Should().Contain("overview", "arXiv");
            Mocker.GetMock<IWorkService>().Verify(s => s.UpdateMany(It.Is<List<Work>>(l => l.Count == 149)));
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

        // #114: a refresh used to replace arXiv's date and time with OpenAlex's bare date
        [Test]
        public void should_ask_within_a_week_for_a_lost_arxiv_date()
        {
            _saved.AddRange(Enumerable.Range(1, 150).Select(i => new ProviderRecord { Provider = "arXiv", Identifier = $"2601.{i:D5}", Found = true, Checked = DateTime.UtcNow.AddDays(-8) }));
            _saved[2].Checked = DateTime.UtcNow.AddDays(-6);
            _workVersions.Add(new WorkVersion { WorkId = 3, ForeignVersionId = "W3:arxiv:2601.00003", ArxivVersion = 1, ReleaseDate = new DateTime(1997, 9, 19) });
            _workVersions.Add(new WorkVersion { WorkId = 1, ForeignVersionId = "W1:arxiv:2601.00001", ArxivVersion = 2, ReleaseDate = new DateTime(2026, 6, 1) });
            _workVersions.Add(new WorkVersion { WorkId = 2, ForeignVersionId = "W2:arxiv:2601.00002", ArxivVersion = 2, ReleaseDate = new DateTime(2026, 6, 1, 16, 30, 0) });

            Execute();

            _asked.Should().ContainSingle().Which.Should().Equal("2601.00001");
        }

        // #99: a new arXiv version of a monitored work is found within days, not months
        [Test]
        public void should_ask_about_monitored_works_every_week()
        {
            _saved.AddRange(Enumerable.Range(1, 150).Select(i => new ProviderRecord { Provider = "arXiv", Identifier = $"2601.{i:D5}", Found = true, Checked = DateTime.UtcNow.AddDays(-8) }));
            _works[0].Monitored = true;
            _works[1].Monitored = true;
            _saved[1].Checked = DateTime.UtcNow.AddDays(-6);

            Execute();

            _asked.Should().ContainSingle().Which.Should().Equal("2601.00001");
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
            Subject.Handle(new ResearcherRefreshCompleteEvent(new Researcher { Id = 7 }));

            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.Is<FillInFromArxivCommand>(c => c.ResearcherId == 7), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()));
        }

        // #62: the arXiv copy gets the latest version's number, date and PDF; the main copy keeps its own
        [Test]
        public void should_update_the_arxiv_copy_to_the_latest_version()
        {
            _works[0].ForeignWorkId = "W1";
            var copy = new WorkVersion { WorkId = 1, ForeignVersionId = "W1:arxiv:2601.00001", Overview = string.Empty, ArxivVersion = 1, PdfUrl = "https://arxiv.org/pdf/2601.00001v1" };
            _workVersions.Add(copy);
            Mocker.GetMock<IArxivProxy>()
                .Setup(s => s.GetEntries(It.IsAny<IEnumerable<string>>()))
                .Returns(new List<ArxivEntry> { new () { Id = "2601.00001", Version = 3, Published = new DateTime(2026, 1, 5), Updated = new DateTime(2026, 6, 1) } });

            Execute();

            copy.ArxivVersion.Should().Be(3);
            copy.PdfUrl.Should().Be("https://arxiv.org/pdf/2601.00001v3");
            copy.ReleaseDate.Should().Be(new DateTime(2026, 6, 1));
            copy.VersionType.Should().Be(VersionType.Preprint);
            copy.IsOpenAccess.Should().BeTrue();
            _workVersions[0].ArxivVersion.Should().BeNull();
            Mocker.GetMock<IWorkVersionService>().Verify(s => s.UpdateMany(It.Is<List<WorkVersion>>(l => l.Contains(copy))));
        }

        // #100: the copy keeps the key of the preprint it came with
        [Test]
        public void should_update_the_arxiv_copy_of_a_merged_preprint()
        {
            _works[0].ForeignWorkId = "W2";
            var copy = new WorkVersion { WorkId = 1, ForeignVersionId = "W1:arxiv:2601.00001", Overview = string.Empty };
            _workVersions.Add(copy);

            Execute();

            copy.ArxivVersion.Should().Be(1);
        }

        [Test]
        public void should_leave_an_up_to_date_arxiv_copy_alone()
        {
            var copy = new WorkVersion { ArxivVersion = 2, PdfUrl = "https://arxiv.org/pdf/2601.00001v2", ReleaseDate = new DateTime(2026, 6, 1) };

            ArxivFillInService.UpdateArxivCopy(copy, new ArxivEntry { Id = "2601.00001", Version = 2, Updated = new DateTime(2026, 6, 1) }).Should().BeFalse();
            ArxivFillInService.UpdateArxivCopy(null, new ArxivEntry { Id = "2601.00001", Version = 2 }).Should().BeFalse();
            ArxivFillInService.UpdateArxivCopy(copy, null).Should().BeFalse();
        }

        [Test]
        public void should_ask_again_for_an_arxiv_copy_without_a_version()
        {
            _saved.AddRange(Enumerable.Range(1, 150).Select(i => new ProviderRecord { Provider = "arXiv", Identifier = $"2601.{i:D5}", Found = true, Checked = DateTime.UtcNow.AddDays(-1) }));
            _works[0].ForeignWorkId = "W1";
            _works[1].ForeignWorkId = "W2";
            _workVersions.Add(new WorkVersion { WorkId = 1, ForeignVersionId = "W1:arxiv:2601.00001", Overview = string.Empty });
            _workVersions.Add(new WorkVersion { WorkId = 2, ForeignVersionId = "W2:arxiv:2601.00002", Overview = string.Empty, ArxivVersion = 1 });

            Execute();

            _asked.Should().ContainSingle().Which.Should().Equal("2601.00001");
            _workVersions.Single(e => e.ForeignVersionId == "W1:arxiv:2601.00001").ArxivVersion.Should().Be(1);
        }
    }
}
