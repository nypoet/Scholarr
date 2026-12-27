using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Organizer;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class NestedFileNameBuilderFixture : CoreTest<FileNameBuilder>
    {
        private Researcher _artist;
        private Work _album;
        private WorkVersion _release;
        private WorkFile _trackFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _artist = Builder<Researcher>
                    .CreateNew()
                    .With(s => s.Name = "AuthorName")
                    .With(s => s.Metadata = new ResearcherMetadata
                    {
                        Disambiguation = "US Author",
                        Name = "AuthorName"
                    })
                    .Build();

            _album = Builder<Work>
                .CreateNew()
                .With(s => s.Researcher = _artist)
                .With(s => s.ResearcherMetadata = _artist.Metadata.Value)
                .With(s => s.Title = "A Novel")
                .With(s => s.ReleaseDate = new DateTime(2020, 1, 15))
                .With(s => s.CollectionLinks = new List<CollectionWorkLink>())
                .Build();

            _release = Builder<WorkVersion>
                .CreateNew()
                .With(s => s.Monitored = true)
                .With(s => s.Work = _album)
                .With(s => s.Title = "A Novel")
                .With(s => s.ReleaseDate = new DateTime(2020, 1, 15))
                .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameWorks = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _trackFile = Builder<WorkFile>.CreateNew()
                .With(e => e.Quality = new QualityModel(Quality.MOBI))
                .With(e => e.ReleaseGroup = "ScholarrTest")
                .Build();

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
        }

        private void WithCollection()
        {
            _album.CollectionLinks = new List<CollectionWorkLink>
            {
                new CollectionWorkLink
                {
                    Collection = new Collection
                    {
                        Title = "A Series",
                    },
                    Position = "2-3",
                    CollectionPosition = 1
                }
            };
        }

        [Test]
        public void should_build_nested_standard_track_filename_with_forward_slash()
        {
            WithCollection();

            _namingConfig.StandardWorkFormat = "{Book Series}/{Book SeriesTitle - }{Book Title} {(Release Year)}";

            var name = Subject.BuildWorkFileName(_artist, _release, _trackFile)
                .Should().Be("A Series\\A Series #2-3 - A Novel (2020)".AsOsAgnostic());
        }

        [Test]
        public void should_build_standard_track_filename_with_forward_slash()
        {
            _namingConfig.StandardWorkFormat = "{Book Series}/{Book SeriesTitle - }{Book Title} {(Release Year)}";

            Subject.BuildWorkFileName(_artist, _release, _trackFile)
                .Should().Be("A Novel (2020)".AsOsAgnostic());
        }

        [Test]
        public void should_build_nested_standard_track_filename_with_back_slash()
        {
            WithCollection();

            _namingConfig.StandardWorkFormat = "{Book Series}\\{Book SeriesTitle - }{Book Title} {(Release Year)}";

            Subject.BuildWorkFileName(_artist, _release, _trackFile)
                   .Should().Be("A Series\\A Series #2-3 - A Novel (2020)".AsOsAgnostic());
        }

        [Test]
        public void should_build_standard_track_filename_with_back_slash()
        {
            _namingConfig.StandardWorkFormat = "{Book Series}\\{Book SeriesTitle - }{Book Title} {(Release Year)}";

            Subject.BuildWorkFileName(_artist, _release, _trackFile)
                .Should().Be("A Novel (2020)".AsOsAgnostic());
        }
    }
}
