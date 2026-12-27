using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Organizer;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class TitleTheFixture : CoreTest<FileNameBuilder>
    {
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;
        private WorkFile _trackFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>
                    .CreateNew()
                    .With(s => s.Name = "Alien Ant Farm")
                    .Build();

            var collection = Builder<Collection>
                .CreateNew()
                .With(x => x.Title = "Series Title")
                .Build();

            var collectionLink = Builder<CollectionWorkLink>
                .CreateListOfSize(1)
                .All()
                .With(s => s.Position = "1-2")
                .With(s => s.Collection = collection)
                .BuildListOfNew();

            _work = Builder<Work>
                    .CreateNew()
                    .With(s => s.Title = "Anthology")
                    .With(s => s.ResearcherMetadata = _researcher.Metadata.Value)
                    .With(s => s.CollectionLinks = collectionLink)
                    .Build();

            _workVersion = Builder<WorkVersion>
                .CreateNew()
                .With(s => s.Title = _work.Title)
                .With(s => s.Work = _work)
                .Build();

            _trackFile = new WorkFile { Quality = new QualityModel(Quality.MP3), ReleaseGroup = "ScholarrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameWorks = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [TestCase("The Mist", "Mist, The")]
        [TestCase("A Place to Call Home", "Place to Call Home, A")]
        [TestCase("An Adventure in Space and Time", "Adventure in Space and Time, An")]
        [TestCase("The Flash (2010)", "Flash, The (2010)")]
        [TestCase("A League Of Their Own (AU)", "League Of Their Own, A (AU)")]
        [TestCase("The Fixer (ZH) (2015)", "Fixer, The (ZH) (2015)")]
        [TestCase("The Sixth Sense 2 (Thai)", "Sixth Sense 2, The (Thai)")]
        [TestCase("The Amazing Race (Latin America)", "Amazing Race, The (Latin America)")]
        [TestCase("The Rat Pack (A&E)", "Rat Pack, The (A&E)")]
        [TestCase("The Climax: I (Almost) Got Away With It (2016)", "Climax - I (Almost) Got Away With It, The (2016)")]
        public void should_get_expected_title_back(string name, string expected)
        {
            _researcher.Name = name;
            _namingConfig.StandardWorkFormat = "{Author NameThe}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(expected);
        }

        [TestCase("A")]
        [TestCase("Anne")]
        [TestCase("Theodore")]
        [TestCase("3%")]
        public void should_not_change_title(string name)
        {
            _researcher.Name = name;
            _namingConfig.StandardWorkFormat = "{Author NameThe}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(name);
        }
    }
}
