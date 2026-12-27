using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class PreprintMatcherFixture
    {
        private const string Title = "Yet Another Proof Of Szemerédi's Theorem";

        private List<WorkVersion> _copies;

        [SetUp]
        public void Setup()
        {
            _copies = new List<WorkVersion>();
        }

        private Work GivenWork(int id, string title, string arxivId, string[] authors, params VersionType[] copies)
        {
            _copies.AddRange(copies.Select(c => new WorkVersion { WorkId = id, VersionType = c }));

            return new Work { Id = id, Title = title, ArxivId = arxivId, WorkAuthors = authors.Select(a => new WorkAuthor { Name = a }).ToList() };
        }

        private Work GivenPaper(int id = 2, string title = Title, string arxivId = null)
        {
            return GivenWork(id, title, arxivId, new[] { "Terence C. Tao", "Ben J. Green" }, VersionType.Published, VersionType.Preprint);
        }

        private Work GivenPreprint(string title = Title, string arxivId = "1002.2254")
        {
            return GivenWork(1, title, arxivId, new[] { "B. Green", "T. Tao" }, VersionType.Preprint);
        }

        private List<(int, int)> Find(params Work[] works)
        {
            var possible = PreprintMatcher.Possible(works.ToList());

            return PreprintMatcher.Find(possible, _copies.ToLookup(c => c.WorkId)).Select(p => (p.Preprint.Id, p.Published.Id)).ToList();
        }

        [Test]
        public void should_match_the_same_title_and_authors_whatever_the_accents_capitals_and_order()
        {
            Find(GivenPreprint("Yet another proof of Szemeredi's  theorem"), GivenPaper()).Should().Equal((1, 2));
        }

        [Test]
        public void should_match_the_same_arxiv_number_with_another_title()
        {
            Find(GivenPreprint("The Mobius and Nilsequences Conjecture", "0807.1736"),
                 GivenPaper(2, "The Möbius function is strongly orthogonal to nilsequences", "0807.1736")).Should().Equal((1, 2));
        }

        // An announcement is a paper of its own, and so is a second part
        [TestCase("A counterexample to the periodic tiling conjecture (announcement)", "A counterexample to the periodic tiling conjecture")]
        [TestCase("Recent progress on the restriction conjecture", "Some Recent Progress on the Restriction Conjecture")]
        [TestCase("An inverse theorem for the Gowers U^3 norm", "An inverse theorem for the Gowers U^4 norm")]
        [TestCase("Editorial note", "Editorial note")]
        public void should_not_match_similar_or_very_short_titles(string preprint, string paper)
        {
            Find(GivenPreprint(preprint), GivenPaper(2, paper)).Should().BeEmpty();
        }

        [Test]
        public void should_not_match_when_two_papers_fit()
        {
            Find(GivenPreprint(), GivenPaper(2), GivenPaper(3)).Should().BeEmpty();
        }

        [Test]
        public void should_not_match_other_authors_or_another_arxiv_number()
        {
            Find(GivenPreprint(), GivenWork(2, Title, null, new[] { "Terence C. Tao" }, VersionType.Published)).Should().BeEmpty();
            Find(GivenPreprint(), GivenPaper(3, Title, "0711.3191")).Should().BeEmpty();
        }

        [Test]
        public void should_not_match_a_work_that_may_be_more_than_a_preprint()
        {
            Find(GivenWork(1, Title, null, new[] { "Ben Green", "Terence Tao" }, VersionType.Preprint, VersionType.Unknown), GivenPaper()).Should().BeEmpty();
        }
    }
}
