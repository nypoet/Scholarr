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
    public class CleanTitleFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Name = "Avenged Sevenfold")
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
                    .With(s => s.Title = "Hail to the King")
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

        [TestCase("Florence + the Machine", "Florence + the Machine")]
        [TestCase("Beyoncé X10", "Beyoncé X10")]
        [TestCase("Girlfriends' Guide to Divorce", "Girlfriends Guide to Divorce")]
        [TestCase("Rule #23: Never Lie to the Kids", "Rule #23 Never Lie to the Kids")]
        [TestCase("Anne Hathaway/Florence + The Machine", "Anne Hathaway Florence + The Machine")]
        [TestCase("Chris Rock/Prince", "Chris Rock Prince")]
        [TestCase("Karma's a B*tch!", "Karmas a B-tch!")]
        [TestCase("Ke$ha: My Crazy Beautiful Life", "Ke$ha My Crazy Beautiful Life")]
        [TestCase("$#*! My Dad Says", "$#-! My Dad Says")]
        [TestCase("Free! - Iwatobi Swim Club", "Free! Iwatobi Swim Club")]
        [TestCase("Tamara Ecclestone: Billion $$ Girl", "Tamara Ecclestone Billion $$ Girl")]
        [TestCase("Marvel's Agents of S.H.I.E.L.D.", "Marvels Agents of S.H.I.E.L.D")]
        [TestCase("Castle (2009)", "Castle 2009")]
        [TestCase("Law & Order (UK)", "Law and Order UK")]
        [TestCase("Is this okay?", "Is this okay")]
        [TestCase("[a] title", "a title")]
        [TestCase("backslash \\ backlash", "backslash backlash")]
        [TestCase("I'm the Boss", "Im the Boss")]
        public void should_get_expected_title_back(string name, string expected)
        {
            _researcher.Name = name;
            _namingConfig.StandardWorkFormat = "{Author CleanName}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(expected);
        }
    }
}
