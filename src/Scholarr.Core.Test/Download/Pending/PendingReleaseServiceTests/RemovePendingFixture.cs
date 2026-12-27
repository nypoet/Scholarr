using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Crypto;
using Scholarr.Core.Books;
using Scholarr.Core.Download.Pending;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemovePendingFixture : CoreTest<PendingReleaseService>
    {
        private List<PendingRelease> _pending;
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _pending = new List<PendingRelease>();

            _work = Builder<Work>.CreateNew()
                                       .Build();

            Mocker.GetMock<IPendingReleaseRepository>()
                 .Setup(s => s.AllByResearcherId(It.IsAny<int>()))
                 .Returns(_pending);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_pending);

            Mocker.GetMock<IResearcherService>()
                  .Setup(s => s.GetResearcher(It.IsAny<int>()))
                  .Returns(new Researcher());

            Mocker.GetMock<IResearcherService>()
                  .Setup(s => s.GetResearchers(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Researcher> { new Researcher() });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Researcher>(), null))
                  .Returns(new List<Work> { _work });
        }

        private void AddPending(int id, string work)
        {
            _pending.Add(new PendingRelease
            {
                Id = id,
                Title = "Author.Title-Book.Title.abc-Scholarr",
                ParsedWorkInfo = new ParsedWorkInfo { BookTitle = work },
                Release = Builder<ReleaseInfo>.CreateNew().Build()
            });
        }

        [Test]
        public void should_remove_same_release()
        {
            AddPending(id: 1, work: "Book");

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-book{1}", 1, _work.Id));

            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1);
        }

        [Test]
        public void should_remove_multiple_releases_release()
        {
            AddPending(id: 1, work: "Book 1");
            AddPending(id: 2, work: "Book 2");
            AddPending(id: 3, work: "Book 3");
            AddPending(id: 4, work: "Book 3");

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-book{1}", 3, _work.Id));

            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(3, 4);
        }

        [Test]
        public void should_not_remove_diffrent_works()
        {
            AddPending(id: 1, work: "Book 1");
            AddPending(id: 2, work: "Book 1");
            AddPending(id: 3, work: "Book 2");
            AddPending(id: 4, work: "Book 3");

            var queueId = HashConverter.GetHashInt31(string.Format("pending-{0}-book{1}", 1, _work.Id));

            Subject.RemovePendingQueueItems(queueId);

            AssertRemoved(1, 2);
        }

        private void AssertRemoved(params int[] ids)
        {
            Mocker.GetMock<IPendingReleaseRepository>().Verify(c => c.DeleteMany(It.Is<IEnumerable<int>>(s => s.SequenceEqual(ids))));
        }
    }
}
