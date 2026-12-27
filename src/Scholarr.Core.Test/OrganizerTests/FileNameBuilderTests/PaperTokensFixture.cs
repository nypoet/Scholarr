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
    // Paper naming tokens (#44), with Thaier S. Hayajneh's most-cited work as the example
    [TestFixture]
    public class PaperTokensFixture : CoreTest<FileNameBuilder>
    {
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;
        private WorkFile _file;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            var metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh", NameLastFirst = "Hayajneh, Thaier S." };

            _researcher = Builder<Researcher>.CreateNew()
                .With(a => a.Name = metadata.Name)
                .With(a => a.Metadata = metadata)
                .Build();

            _work = Builder<Work>.CreateNew()
                .With(b => b.Title = "Healthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring")
                .With(b => b.ForeignWorkId = "W2805383889")
                .With(b => b.ReleaseDate = new DateTime(2018, 6, 6))
                .With(b => b.Doi = "10.1007/s10916-018-0982-x")
                .With(b => b.ArxivId = null)
                .With(b => b.WorkType = "article")
                .With(b => b.VenueName = "Journal of Medical Systems")
                .With(b => b.ResearcherMetadata = metadata)
                .With(b => b.WorkAuthors = new List<WorkAuthor> { new () { Position = 1, Name = "Kristen N. Griggs" }, new () { Position = 2, Name = "Olya Ossipova" } })
                .With(b => b.Citekey = "griggsHealthcareBlockchainSystem2018")
                .With(b => b.CollectionLinks = new List<CollectionWorkLink>())
                .Build();

            _workVersion = Builder<WorkVersion>.CreateNew()
                .With(e => e.Title = _work.Title)
                .With(e => e.ReleaseDate = null)
                .With(e => e.Disambiguation = null)
                .With(e => e.Work = _work)
                .Build();

            _file = Builder<WorkFile>.CreateNew()
                .With(f => f.Part = 1)
                .With(f => f.PartCount = 1)
                .With(f => f.Quality = new QualityModel(Quality.PDF))
                .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameWorks = true;

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(_namingConfig);
            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());
        }

        private string Build(string format)
        {
            _namingConfig.StandardWorkFormat = format;

            return Subject.BuildWorkFileName(_researcher, _workVersion, _file);
        }

        [Test]
        public void default_format_should_name_the_file_after_short_title_and_year()
        {
            Subject.BuildWorkFileName(_researcher, _workVersion, _file)
                .Should().Be("Healthcare Blockchain System Using Smart Contracts (2018)");
        }

        [Test]
        public void should_rename_by_default()
        {
            NamingConfig.Default.RenameWorks.Should().BeTrue();
        }

        [Test]
        public void default_researcher_folder_should_be_the_researcher_name()
        {
            Subject.GetResearcherFolder(_researcher).Should().Be("Thaier S. Hayajneh");
        }

        [Test]
        public void should_use_the_researcher_and_openalex_id_until_the_authors_are_known()
        {
            _work.WorkAuthors = new List<WorkAuthor>();
            _work.Citekey = null;

            Build("{Work FirstAuthor}").Should().Be("Hayajneh");
            Build("{Work Citekey}").Should().Be("W2805383889");
        }

        [TestCase("{Researcher Name}", "Thaier S. Hayajneh")]
        [TestCase("{Researcher LastName}", "Hayajneh")]
        [TestCase("{Work Title}", "Healthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring")]
        [TestCase("{Work ShortTitle}", "Healthcare Blockchain System Using Smart Contracts")]
        [TestCase("{Work Year}", "2018")]
        [TestCase("{Work FirstAuthor}", "Griggs")]
        [TestCase("{Work Citekey}", "griggsHealthcareBlockchainSystem2018")]
        [TestCase("{Work Doi}", "10.1007_s10916-018-0982-x")]
        [TestCase("{Work Type}", "Article")]
        [TestCase("{Work OpenAlexId}", "W2805383889")]
        [TestCase("{Venue}", "Journal of Medical Systems")]
        [TestCase("{Researcher.LastName}.{Work.Year}", "Hayajneh.2018")]
        public void should_replace_paper_token(string format, string expected)
        {
            Build(format).Should().Be(expected);
        }

        [TestCase("{Author Name}", "{Researcher Name}")]
        [TestCase("{Author SortName}", "{Researcher SortName}")]
        [TestCase("{Book Title}", "{Work Title}")]
        [TestCase("{Book CleanTitleNoSub}", "{Work CleanTitleNoSub}")]
        public void readarr_token_should_match_its_new_name(string oldToken, string newToken)
        {
            Build(oldToken).Should().Be(Build(newToken)).And.NotBeEmpty();
        }

        [Test]
        public void should_write_nd_when_the_work_has_no_date()
        {
            _work.ReleaseDate = null;

            Build(NamingConfig.DefaultWorkFormat).Should().Be("Healthcare Blockchain System Using Smart Contracts (n.d.)");
        }

        [Test]
        public void should_drop_missing_ids_and_venue_with_their_separators()
        {
            _work.Doi = null;
            _work.VenueName = null;

            Build("{Work Year}{ - Work Doi}{ - Venue}{ - Work ArxivId}").Should().Be("2018");
        }

        [TestCase("hep-th/9901001", "hep-th_9901001")]
        [TestCase("2401.01234", "2401.01234")]
        public void should_replace_slash_in_arxiv_id(string arxivId, string expected)
        {
            _work.ArxivId = arxivId;

            Build("{Work ArxivId}").Should().Be(expected);
        }

        [TestCase("conference-paper", "Conference paper")]
        [TestCase("book-chapter", "Book chapter")]
        public void should_name_the_work_type(string workType, string expected)
        {
            _work.WorkType = workType;

            Build("{Work Type}").Should().Be(expected);
        }

        [Test]
        public void new_tokens_should_pass_format_validation()
        {
            FileNameBuilder.WorkTitleRegex.IsMatch(NamingConfig.DefaultWorkFormat).Should().BeTrue();
            FileNameBuilder.WorkTitleRegex.IsMatch("{Work Citekey}{ (PartNumber)}").Should().BeTrue();
            FileNameBuilder.PartRegex.IsMatch(NamingConfig.DefaultWorkFormat).Should().BeTrue();
            FileNameBuilder.ResearcherNameRegex.IsMatch(NamingConfig.DefaultResearcherFolderFormat).Should().BeTrue();
        }

        [Test]
        public void migration_should_set_the_current_default()
        {
            Scholarr.Core.Datastore.Migration.paper_naming_format.PaperBookFormat.Should().Be(NamingConfig.DefaultWorkFormat);
            Scholarr.Core.Datastore.Migration.paper_naming_format.PaperAuthorFolderFormat.Should().Be(NamingConfig.DefaultResearcherFolderFormat);
        }

        // #52: which version the file is
        [TestCase(1, 1, "", "")]
        [TestCase(5, 3, "Preprint", "v3")]
        [TestCase(6, 1, "Accepted", "")]
        [TestCase(7, 2, "Published", "")]
        public void should_name_the_version(int quality, int revision, string versionType, string version)
        {
            _file.Quality = new QualityModel(Quality.FindById(quality), new Revision(version: revision));

            Build("{Version Type}").Should().Be(versionType);
            Build("{Version}").Should().Be(version);
        }

        [Test]
        public void should_add_the_version_with_separators_only_when_known()
        {
            _file.Quality = new QualityModel(Quality.PreprintPDF, new Revision(version: 3));
            Build("{Work ShortTitle} ({Work Year}){ - Version Type}{ Version}").Should().Be("Healthcare Blockchain System Using Smart Contracts (2018) - Preprint v3");

            _file.Quality = new QualityModel(Quality.PDF);
            Build("{Work ShortTitle} ({Work Year}){ - Version Type}{ Version}").Should().Be("Healthcare Blockchain System Using Smart Contracts (2018)");

            // #70: a preprint without an arXiv version
            _file.Quality = new QualityModel(Quality.PreprintPDF, new Revision(version: 0));
            Build("{Work ShortTitle} ({Work Year}){ - Version Type}{ Version}").Should().Be("Healthcare Blockchain System Using Smart Contracts (2018) - Preprint");
        }

        [Test]
        public void a_preprint_version_should_not_be_called_proper()
        {
            _file.Quality = new QualityModel(Quality.PreprintPDF, new Revision(version: 2));
            Build("{Quality Proper}").Should().BeEmpty();

            _file.Quality = new QualityModel(Quality.PublishedPDF, new Revision(version: 2));
            Build("{Quality Proper}").Should().Be("Proper");
        }
    }
}
