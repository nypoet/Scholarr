using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.ImportLists;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.ImportListTests
{
    public class ImportListSyncServiceFixture : CoreTest<ImportListSyncService>
    {
        private List<ImportListItemInfo> _importListReports;

        [SetUp]
        public void SetUp()
        {
            var importListItem1 = new ImportListItemInfo
            {
                Author = "Linkin Park"
            };

            _importListReports = new List<ImportListItemInfo> { importListItem1 };

            var mockImportList = new Mock<IImportList>();

            Mocker.GetMock<IFetchAndParseImportList>()
                .Setup(v => v.Fetch())
                .Returns(_importListReports);

            Mocker.GetMock<ISearchForNewAuthor>()
                .Setup(v => v.SearchForNewAuthor(It.IsAny<string>()))
                .Returns(new List<Author>());

            Mocker.GetMock<ISearchForNewWork>()
                .Setup(v => v.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                .Returns(new List<Work>());

            Mocker.GetMock<ISearchForNewWork>()
                .Setup(v => v.SearchByOpenAlexId(It.IsAny<string>()))
                .Returns<string>(id => new List<Work>
                {
                    Builder<Work>
                .CreateNew()
                .With(b => b.AuthorMetadata = Builder<AuthorMetadata>.CreateNew().Build())
                .With(b => b.ForeignBookId = "4321")
                .With(b => b.Editions = Builder<Edition>
                    .CreateListOfSize(1)
                    .TheFirst(1)
                    .With(e => e.ForeignEditionId = id)
                    .With(e => e.Monitored = true)
                    .BuildList())
                .Build()
                });

            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.Get(It.IsAny<int>()))
                .Returns(new ImportListDefinition { ShouldMonitor = ImportListMonitorType.SpecificBook });

            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.AutomaticAddEnabled(It.IsAny<bool>()))
                .Returns(new List<IImportList> { mockImportList.Object });

            Mocker.GetMock<IFetchAndParseImportList>()
                .Setup(v => v.Fetch())
                .Returns(_importListReports);

            Mocker.GetMock<IImportListExclusionService>()
                .Setup(v => v.All())
                .Returns(new List<ImportListExclusion>());

            Mocker.GetMock<IAddWorkService>()
                .Setup(v => v.AddWorks(It.IsAny<List<Work>>(), false))
                .Returns<List<Work>, bool>((x, y) => x);

            Mocker.GetMock<IAddAuthorService>()
                .Setup(v => v.AddAuthors(It.IsAny<List<Author>>(), false))
                .Returns<List<Author>, bool>((x, y) => x);
        }

        private void WithWork()
        {
            _importListReports.First().Work = "Meteora";
        }

        private void WithAuthorId()
        {
            _importListReports.First().AuthorForeignId = "f59c5520-5f46-4d2c-b2c4-822eabf53419";
        }

        private void WithWorkId()
        {
            _importListReports.First().EditionForeignId = "1234";
        }

        private void WithSecondWork()
        {
            var importListItem2 = new ImportListItemInfo
            {
                Author = "Linkin Park",
                AuthorForeignId = "f59c5520-5f46-4d2c-b2c4-822eabf53419",
                Work = "Meteora 2",
                EditionForeignId = "5678",
                WorkForeignId = "8765"
            };
            _importListReports.Add(importListItem2);
        }

        private void WithExistingAuthor()
        {
            Mocker.GetMock<IAuthorService>()
                .Setup(v => v.FindById(_importListReports.First().AuthorForeignId))
                .Returns(new Author { Id = 1, ForeignAuthorId = _importListReports.First().AuthorForeignId });
        }

        private void WithExistingWork()
        {
            Mocker.GetMock<IWorkService>()
                .Setup(v => v.FindById("4321"))
                .Returns(new Work { Id = 1, ForeignBookId = _importListReports.First().WorkForeignId });
        }

        private void WithExcludedAuthor()
        {
            Mocker.GetMock<IImportListExclusionService>()
                .Setup(v => v.All())
                .Returns(new List<ImportListExclusion>
                {
                    new ImportListExclusion
                    {
                        ForeignId = "f59c5520-5f46-4d2c-b2c4-822eabf53419"
                    }
                });
        }

        private void WithExcludedWork()
        {
            Mocker.GetMock<IImportListExclusionService>()
                .Setup(v => v.All())
                .Returns(new List<ImportListExclusion>
                {
                    new ImportListExclusion
                    {
                        ForeignId = "4321"
                    }
                });
        }

        private void WithMonitorType(ImportListMonitorType monitor)
        {
            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.Get(It.IsAny<int>()))
                .Returns(new ImportListDefinition { ShouldMonitor = monitor });
        }

        [Test]
        public void should_search_if_author_title_and_no_author_id()
        {
            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<ISearchForNewAuthor>()
                .Verify(v => v.SearchForNewAuthor(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_not_search_if_author_title_and_author_id()
        {
            WithAuthorId();
            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<ISearchForNewAuthor>()
                .Verify(v => v.SearchForNewAuthor(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_search_if_work_title_and_no_work_id()
        {
            WithWork();
            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<ISearchForNewWork>()
                .Verify(v => v.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_not_search_if_work_title_and_work_id()
        {
            WithAuthorId();
            WithWorkId();
            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<ISearchForNewWork>()
                .Verify(v => v.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_search_if_all_info()
        {
            WithAuthorId();
            WithWork();
            WithWorkId();
            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<ISearchForNewAuthor>()
                .Verify(v => v.SearchForNewAuthor(It.IsAny<string>()), Times.Never());

            Mocker.GetMock<ISearchForNewWork>()
                .Verify(v => v.SearchForNewWork(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_skip_item_and_finish_sync_when_metadata_lookup_fails()
        {
            Mocker.GetMock<ISearchForNewAuthor>()
                .Setup(v => v.SearchForNewAuthor(It.IsAny<string>()))
                .Throws(new MetadataProviderException("Provider unavailable"));

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Count == 0), false));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_add_if_existing_author()
        {
            WithAuthorId();
            WithExistingAuthor();

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Count == 0), false));
        }

        [Test]
        public void should_not_add_if_existing_work()
        {
            WithWorkId();
            WithExistingWork();

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Count == 0), false));
        }

        [Test]
        public void should_add_if_existing_author_but_new_work()
        {
            WithWorkId();
            WithAuthorId();
            WithExistingAuthor();

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddWorkService>()
                .Verify(v => v.AddWorks(It.Is<List<Work>>(t => t.Count == 1), false));
        }

        [TestCase(ImportListMonitorType.None, false)]
        [TestCase(ImportListMonitorType.SpecificBook, true)]
        [TestCase(ImportListMonitorType.EntireAuthor, true)]
        public void should_add_if_not_existing_author(ImportListMonitorType monitor, bool expectedAuthorMonitored)
        {
            WithAuthorId();
            WithMonitorType(monitor);

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Count == 1 && t.First().Monitored == expectedAuthorMonitored), false));
        }

        [TestCase(ImportListMonitorType.None, false)]
        [TestCase(ImportListMonitorType.SpecificBook, true)]
        [TestCase(ImportListMonitorType.EntireAuthor, true)]
        public void should_add_if_not_existing_work(ImportListMonitorType monitor, bool expectedWorkMonitored)
        {
            WithWorkId();
            WithMonitorType(monitor);

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddWorkService>()
                .Verify(v => v.AddWorks(It.Is<List<Work>>(t => t.Count == 1 && t.First().Monitored == expectedWorkMonitored), false));
        }

        [Test]
        public void should_not_add_author_if_excluded_author()
        {
            WithAuthorId();
            WithExcludedAuthor();

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Count == 0), false));
        }

        [Test]
        public void should_not_add_work_if_excluded_work()
        {
            WithWorkId();
            WithExcludedWork();

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddWorkService>()
                .Verify(v => v.AddWorks(It.Is<List<Work>>(t => t.Count == 0), false));
        }

        [Test]
        public void should_not_add_work_if_excluded_author()
        {
            WithWorkId();
            WithAuthorId();
            WithExcludedAuthor();

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddWorkService>()
                .Verify(v => v.AddWorks(It.Is<List<Work>>(t => t.Count == 0), false));
        }

        [TestCase(ImportListMonitorType.None, 0, false)]
        [TestCase(ImportListMonitorType.SpecificBook, 2, true)]
        [TestCase(ImportListMonitorType.EntireAuthor, 0, true)]
        public void should_add_two_works(ImportListMonitorType monitor, int expectedWorksMonitored, bool expectedAuthorMonitored)
        {
            WithWork();
            WithWorkId();
            WithSecondWork();
            WithAuthorId();
            WithMonitorType(monitor);

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddWorkService>()
                .Verify(v => v.AddWorks(It.Is<List<Work>>(t => t.Count == 2), false));
            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Count == 1 &&
                                                                   t.First().AddOptions.BooksToMonitor.Count == expectedWorksMonitored &&
                                                                   t.First().Monitored == expectedAuthorMonitored), false));
        }

        [Test]
        public void should_not_fetch_if_no_lists_are_enabled()
        {
            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.AutomaticAddEnabled(It.IsAny<bool>()))
                .Returns(new List<IImportList>());

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IFetchAndParseImportList>()
                .Verify(v => v.Fetch(), Times.Never);
        }

        [Test]
        public void should_not_process_if_no_items_are_returned()
        {
            Mocker.GetMock<IFetchAndParseImportList>()
                .Setup(v => v.Fetch())
                .Returns(new List<ImportListItemInfo>());

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IImportListExclusionService>()
                .Verify(v => v.All(), Times.Never);
        }

        // #102
        [TestCase(ListWorksTypes.Added, ListWorksTypes.Added, ListWorksTypes.Added)]
        [TestCase(ListWorksTypes.Added, ListWorksTypes.All, ListWorksTypes.All)]
        [TestCase(ListWorksTypes.All, ListWorksTypes.Added, ListWorksTypes.All)]
        public void should_add_a_researcher_with_the_works_the_lists_ask_for(ListWorksTypes first, ListWorksTypes second, ListWorksTypes expected)
        {
            WithWork();
            WithAuthorId();
            WithWorkId();
            WithSecondWork();
            _importListReports[0].ListWorks = first;
            _importListReports[1].ListWorks = second;

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IAddAuthorService>()
                .Verify(v => v.AddAuthors(It.Is<List<Author>>(t => t.Single().ListWorks == expected), false));
        }
    }
}
