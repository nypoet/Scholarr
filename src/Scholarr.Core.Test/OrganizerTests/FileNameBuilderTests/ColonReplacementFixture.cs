using System;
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
    public class ColonReplacementFixture : CoreTest<FileNameBuilder>
    {
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>
                .CreateNew()
                .With(s => s.Name = "Christopher Hopper")
                .Build();

            var collection = Builder<Collection>
                .CreateNew()
                .With(x => x.Title = "Series: Ruins of the Earth")
                .Build();

            var collectionLink = Builder<CollectionWorkLink>
                .CreateListOfSize(1)
                .All()
                .With(s => s.Position = "1-2")
                .With(s => s.Collection = collection)
                .BuildListOfNew();

            _work = Builder<Work>
                .CreateNew()
                .With(s => s.Title = "Fake: Phantom Deadfall")
                .With(s => s.ResearcherMetadata = _researcher.Metadata.Value)
                .With(s => s.ReleaseDate = new DateTime(2021, 2, 14))
                .With(s => s.CollectionLinks = collectionLink)
                .Build();

            _workVersion = Builder<WorkVersion>
                .CreateNew()
                .With(s => s.Monitored = true)
                .With(s => s.Work = _work)
                .With(s => s.Title = _work.Title)
                .With(s => s.ReleaseDate = new DateTime(2021, 2, 17))
                .Build();

            _workFile = new WorkFile { Quality = new QualityModel(Quality.EPUB), ReleaseGroup = "ScholarrTest" };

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

        [Test]
        public void should_replace_colon_followed_by_space_with_space_dash_space_by_default()
        {
            _namingConfig.StandardWorkFormat = "{Author Name} - {Book SeriesTitle - }{Book Title} {(Release Year)}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _workFile)
                   .Should().Be("Christopher Hopper - Series - Ruins of the Earth #1-2 - Fake - Phantom Deadfall (2021)");
        }

        [TestCase("Fake: Phantom Deadfall", ColonReplacementFormat.Smart, "Christopher Hopper - Series - Ruins of the Earth - Fake - Phantom Deadfall (2021)")]
        [TestCase("Fake: Phantom Deadfall", ColonReplacementFormat.Dash, "Christopher Hopper - Series- Ruins of the Earth - Fake- Phantom Deadfall (2021)")]
        [TestCase("Fake: Phantom Deadfall", ColonReplacementFormat.Delete, "Christopher Hopper - Series Ruins of the Earth - Fake Phantom Deadfall (2021)")]
        [TestCase("Fake: Phantom Deadfall", ColonReplacementFormat.SpaceDash, "Christopher Hopper - Series - Ruins of the Earth - Fake - Phantom Deadfall (2021)")]
        [TestCase("Fake: Phantom Deadfall", ColonReplacementFormat.SpaceDashSpace, "Christopher Hopper - Series - Ruins of the Earth - Fake - Phantom Deadfall (2021)")]
        public void should_replace_colon_followed_by_space_with_expected_result(string workTitle, ColonReplacementFormat replacementFormat, string expected)
        {
            _work.Title = workTitle;
            _namingConfig.StandardWorkFormat = "{Author Name} - {Book Series - }{Book Title} {(Release Year)}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildWorkFileName(_researcher, _workVersion, _workFile)
                .Should().Be(expected);
        }

        [TestCase("Author:Name", ColonReplacementFormat.Smart, "Author-Name")]
        [TestCase("Author:Name", ColonReplacementFormat.Dash, "Author-Name")]
        [TestCase("Author:Name", ColonReplacementFormat.Delete, "AuthorName")]
        [TestCase("Author:Name", ColonReplacementFormat.SpaceDash, "Author -Name")]
        [TestCase("Author:Name", ColonReplacementFormat.SpaceDashSpace, "Author - Name")]
        public void should_replace_colon_with_expected_result(string researcherName, ColonReplacementFormat replacementFormat, string expected)
        {
            _researcher.Name = researcherName;
            _namingConfig.StandardWorkFormat = "{Author Name}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildWorkFileName(_researcher, _workVersion, _workFile)
                .Should().Be(expected);
        }
    }
}
