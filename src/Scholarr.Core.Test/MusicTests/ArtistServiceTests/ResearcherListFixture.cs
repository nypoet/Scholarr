using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Cache;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.ArtistServiceTests
{
    // The list of researchers is kept for a while; a change must not leave the old one in it (#135)
    [TestFixture]
    public class ResearcherListFixture : CoreTest<ResearcherService>
    {
        private List<Researcher> _stored;

        [SetUp]
        public void Setup()
        {
            _stored = new List<Researcher> { new () { Id = 1, Path = "/a" }, new () { Id = 3, Path = "/b" } };

            Mocker.SetConstant<ICacheManager>(new CacheManager());

            var repository = Mocker.GetMock<IResearcherRepository>();
            repository.Setup(r => r.All()).Returns(() => _stored.ToList());
            repository.Setup(r => r.Get(It.IsAny<int>())).Returns<int>(id => _stored.Single(a => a.Id == id));
            repository.Setup(r => r.Delete(It.IsAny<int>())).Callback<int>(id => Change(() => _stored.RemoveAll(a => a.Id == id)));
            repository.Setup(r => r.Insert(It.IsAny<Researcher>())).Callback<Researcher>(a => Change(() => _stored.Add(a))).Returns<Researcher>(a => a);
            repository.Setup(r => r.InsertMany(It.IsAny<IList<Researcher>>())).Callback<IList<Researcher>>(a => Change(() => _stored.AddRange(a)));
            repository.Setup(r => r.Update(It.IsAny<Researcher>())).Callback<Researcher>(a => Change(() => _stored[0] = a)).Returns<Researcher>(a => a);
            repository.Setup(r => r.UpdateMany(It.IsAny<IList<Researcher>>())).Callback<IList<Researcher>>(a => Change(() => _stored = a.ToList()));
        }

        // Something reads the list just before the change is saved
        private void Change(Action change)
        {
            Subject.GetAllResearchers();
            change();
        }

        private IEnumerable<int> Ids()
        {
            return Subject.GetAllResearchers().Select(a => a.Id);
        }

        [Test]
        public void deleted_researcher_should_leave_the_list()
        {
            Subject.DeleteResearcher(3, false);

            Ids().Should().Equal(1);
        }

        [Test]
        public void added_researchers_should_be_in_the_list()
        {
            Subject.AddResearcher(new Researcher { Id = 4 }, false);
            Ids().Should().Equal(1, 3, 4);

            Subject.AddResearchers(new List<Researcher> { new () { Id = 5 } }, false);
            Ids().Should().Equal(1, 3, 4, 5);
        }

        [Test]
        public void edited_researchers_should_be_in_the_list()
        {
            Subject.UpdateResearcher(new Researcher { Id = 1, Path = "/new" });
            Subject.GetAllResearchers().First().Path.Should().Be("/new");

            Subject.UpdateResearchers(new List<Researcher> { new () { Id = 1, Path = "/newer" } }, false);
            Subject.GetAllResearchers().First().Path.Should().Be("/newer");
        }
    }
}
