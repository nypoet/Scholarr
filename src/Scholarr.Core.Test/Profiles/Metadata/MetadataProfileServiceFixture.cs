using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.ImportLists;
using Scholarr.Core.Lifecycle;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Profiles.Metadata
{
    [TestFixture]

    public class MetadataProfileServiceFixture : CoreTest<MetadataProfileService>
    {
        [Test]
        public void init_should_add_default_profiles()
        {
            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.IsAny<MetadataProfile>()), Times.Exactly(2));
        }

        private MetadataProfile GivenNewInstallStandardProfile()
        {
            MetadataProfile standard = null;

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Setup(v => v.Insert(It.Is<MetadataProfile>(p => p.Name == "Standard")))
                  .Callback<MetadataProfile>(p => standard = p);

            Subject.Handle(new ApplicationStartedEvent());

            standard.Id = 1;
            Mocker.GetMock<IMetadataProfileRepository>().Setup(r => r.Get(1)).Returns(standard);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByResearcher(It.IsAny<int>())).Returns(new List<WorkFile>());

            return standard;
        }

        [Test]
        public void new_install_standard_profile_should_suit_scholarly_works()
        {
            var standard = GivenNewInstallStandardProfile();

            standard.MinPopularity.Should().Be(0);
            standard.SkipPartsAndSets.Should().BeFalse();
            standard.AllowedLanguages.Should().BeEmpty();
            standard.SkipMissingDate.Should().BeTrue();
            standard.SkipWorkTypes.Should().Contain("erratum").And.NotContain("article").And.NotContain("conference-paper");
        }

        [Test]
        public void standard_profile_should_keep_unrated_works_in_any_language_including_parts()
        {
            // Works from OpenAlex never have ratings; Readarr's old default hid all of them
            GivenNewInstallStandardProfile();

            var works = new List<WorkResource>
            {
                new () { Id = "https://openalex.org/W1", Title = "A study of tidal estuaries", PublicationYear = 2024, Language = "en" },
                new () { Id = "https://openalex.org/W2", Title = "Étude des estuaires", PublicationYear = 2023, Language = "fr" },
                new () { Id = "https://openalex.org/W3", Title = "Tidal estuaries, Part II", PublicationYear = 2025, Language = "en" }
            };

            var researcher = OpenAlexMapper.MapResearcher(new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "A Researcher" }, works);

            Subject.FilterWorks(researcher, 1).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W1", "W2", "W3");
        }

        [Test]
        public void standard_profile_should_skip_listed_work_types_and_keep_the_rest()
        {
            GivenNewInstallStandardProfile();

            var works = new List<WorkResource>
            {
                new () { Id = "https://openalex.org/W1", Title = "Securing body sensor networks", PublicationYear = 2024, Type = "conference-paper" },
                new () { Id = "https://openalex.org/W2", Title = "Erratum: Securing body sensor networks", PublicationYear = 2024, Type = "erratum" },
                new () { Id = "https://openalex.org/W3", Title = "A type OpenAlex adds later", PublicationYear = 2025, Type = "some-new-type" },
                new () { Id = "https://openalex.org/W4", Title = "Stored before work types", PublicationYear = 2020, Type = "ERRATUM" },
                new () { Id = "https://openalex.org/W5", Title = "Saved before work types existed", PublicationYear = 2019 }
            };

            var researcher = OpenAlexMapper.MapResearcher(new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "A Researcher" }, works);

            Subject.FilterWorks(researcher, 1).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W1", "W3", "W5");
        }

        private static Researcher ResearcherWith(params WorkResource[] works)
        {
            return OpenAlexMapper.MapResearcher(new AuthorResource { Id = "https://openalex.org/A1", DisplayName = "Thaier S. Hayajneh" }, works.ToList());
        }

        private static WorkResource Work(string id, int? year, int citations = 0, string date = null)
        {
            return new WorkResource { Id = "https://openalex.org/" + id, Title = "Work " + id, PublicationYear = year, PublicationDate = date, CitedByCount = citations };
        }

        private void GivenLibraryHas(params string[] foreignWorkIds)
        {
            Mocker.GetMock<IResearcherService>().Setup(s => s.FindById("A1")).Returns(new Researcher { Id = 1, ResearcherMetadataId = 1 });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByResearcherMetadataId(1))
                .Returns(foreignWorkIds.Select(id => new Work { ForeignWorkId = id, AddOptions = new AddWorkOptions { AddType = WorkAddType.Automatic } }).ToList());
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByResearcher(1)).Returns(new List<WorkVersion>());
        }

        [TestCase(2015, null, "W2015", "W2020")]
        [TestCase(null, 2015, "W2010", "W2015")]
        [TestCase(2012, 2018, "W2015")]
        [TestCase(null, null, "W2010", "W2015", "W2020")]
        public void should_add_only_works_within_the_years(int? minYear, int? maxYear, params string[] expected)
        {
            var standard = GivenNewInstallStandardProfile();
            standard.MinYear = minYear;
            standard.MaxYear = maxYear;

            var researcher = ResearcherWith(Work("W2010", 2010), Work("W2015", 2015), Work("W2020", 2020));

            Subject.FilterWorks(researcher, 1).Select(b => b.ForeignWorkId).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void year_limits_should_leave_undated_works_to_the_missing_date_option()
        {
            var standard = GivenNewInstallStandardProfile();
            standard.MinYear = 2015;
            standard.SkipMissingDate = false;

            Subject.FilterWorks(ResearcherWith(Work("W0", null), Work("W2010", 2010)), 1)
                .Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W0");

            standard.SkipMissingDate = true;

            Subject.FilterWorks(ResearcherWith(Work("W0", null), Work("W2010", 2010)), 1).Should().BeEmpty();
        }

        [Test]
        public void should_skip_older_works_below_the_minimum_citations_and_exempt_recent_ones()
        {
            var standard = GivenNewInstallStandardProfile();
            standard.MinCitations = 10;
            standard.CitationGraceYears = 2;
            standard.SkipMissingDate = false;

            var recent = DateTime.UtcNow.AddMonths(-6).ToString("yyyy-MM-dd");
            var researcher = ResearcherWith(
                Work("Wcited", 2018, 1070),
                Work("Wuncited", 2018, 3),
                Work("Wnew", DateTime.UtcNow.Year, 0, recent),
                Work("Wundated", null, 3));

            Subject.FilterWorks(researcher, 1).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("Wcited", "Wnew");
        }

        [Test]
        public void should_not_remove_works_already_in_the_library()
        {
            var standard = GivenNewInstallStandardProfile();
            standard.MinYear = 2015;
            standard.MinCitations = 10;
            GivenLibraryHas("W2010");

            // W2010 was added automatically before the limits; it is old and has few citations
            var researcher = ResearcherWith(Work("W2010", 2010, 3), Work("W2011", 2011, 3));

            Subject.FilterWorks(researcher, 1).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W2010");
        }

        [Test]
        public void readarr_work_options_should_have_no_effect()
        {
            var standard = GivenNewInstallStandardProfile();
            standard.SkipMissingIsbn = true;
            standard.SkipPartsAndSets = true;
            standard.SkipCollectionSecondary = true;

            var researcher = ResearcherWith(Work("W1", 2020), new WorkResource { Id = "https://openalex.org/W2", Title = "Tidal estuaries, Part 1 of 2", PublicationYear = 2021 });

            Subject.FilterWorks(researcher, 1).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W1", "W2");
        }

        [Test]
        public void none_profile_should_add_no_works()
        {
            var none = new MetadataProfile { Id = 2, Name = "None", MinPopularity = MetadataProfileService.NONE_PROFILE_MIN_POPULARITY };
            Mocker.GetMock<IMetadataProfileRepository>().Setup(r => r.Get(2)).Returns(none);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByResearcher(It.IsAny<int>())).Returns(new List<WorkFile>());

            Subject.FilterWorks(ResearcherWith(Work("W1", 2020, 500)), 2).Should().BeEmpty();
        }

        [Test]

        //This confirms that new profiles are added only if no other profiles exists.
        //We don't want to keep adding them back if a user deleted them on purpose.
        public void Init_should_skip_if_any_profiles_already_exist()
        {
            Mocker.GetMock<IMetadataProfileRepository>()
                  .Setup(s => s.All())
                  .Returns(Builder<MetadataProfile>.CreateListOfSize(2).Build().ToList());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.Is<MetadataProfile>(x => x.Name == "Standard")), Times.Never());
        }

        [Test]
        public void init_should_add_none_profile_if_it_doesnt_exist()
        {
            Mocker.GetMock<IMetadataProfileRepository>()
                  .Setup(s => s.All())
                  .Returns(Builder<MetadataProfile>.CreateListOfSize(2).Build().ToList());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.Is<MetadataProfile>(x => x.Name == "None")), Times.Once());
        }

        [Test]
        public void init_should_move_existing_none_profile()
        {
            var profiles = Builder<MetadataProfile>.CreateListOfSize(2)
                .TheFirst(1)
                .With(x => x.Name = MetadataProfileService.NONE_PROFILE_NAME)
                .BuildList();

            Mocker.GetMock<IMetadataProfileRepository>()
                .Setup(s => s.All())
                .Returns(profiles);

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataProfileRepository>()
                .Verify(v => v.Update(It.Is<MetadataProfile>(x => x.Id == profiles.First().Id && x.Name == "None.1")), Times.Once());

            Mocker.GetMock<IMetadataProfileRepository>()
                  .Verify(v => v.Insert(It.Is<MetadataProfile>(x => x.Name == "None")), Times.Once());
        }

        [Test]
        public void should_not_be_able_to_edit_none_profile()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Name = MetadataProfileService.NONE_PROFILE_NAME)
                .Build();

            Assert.Throws<InvalidOperationException>(() => Subject.Update(profile));
        }

        [Test]
        public void should_not_be_able_to_delete_none_profile()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Name = MetadataProfileService.NONE_PROFILE_NAME)
                .Build();

            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_researcher()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 2)
                .Build();

            var researcherList = Builder<Researcher>.CreateListOfSize(3)
                                            .Random(1)
                                            .With(c => c.MetadataProfileId = profile.Id)
                                            .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .All()
                .With(f => f.DefaultMetadataProfileId = 1)
                .BuildList();

            Mocker.GetMock<IResearcherService>().Setup(c => c.GetAllResearchers()).Returns(researcherList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_import_list()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 2)
                .Build();

            var researcherList = Builder<Researcher>.CreateListOfSize(3)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .Random(1)
                .With(c => c.MetadataProfileId = profile.Id)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .All()
                .With(f => f.DefaultMetadataProfileId = 1)
                .BuildList();

            Mocker.GetMock<IResearcherService>().Setup(c => c.GetAllResearchers()).Returns(researcherList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_root_folder()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 2)
                .Build();

            var researcherList = Builder<Researcher>.CreateListOfSize(3)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.MetadataProfileId = 1)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .Random(1)
                .With(f => f.DefaultMetadataProfileId = profile.Id)
                .BuildList();

            Mocker.GetMock<IResearcherService>().Setup(c => c.GetAllResearchers()).Returns(researcherList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<MetadataProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_delete_profile_if_not_assigned_to_researcher_import_list_or_root_folder()
        {
            var profile = Builder<MetadataProfile>.CreateNew()
                .With(p => p.Id = 1)
                .Build();

            var researcherList = Builder<Researcher>.CreateListOfSize(3)
                                            .All()
                                            .With(c => c.MetadataProfileId = 2)
                                            .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.MetadataProfileId = 2)
                .Build().ToList();

            var rootFolders = Builder<RootFolder>.CreateListOfSize(2)
                .All()
                .With(f => f.DefaultMetadataProfileId = 2)
                .BuildList();

            Mocker.GetMock<IResearcherService>().Setup(c => c.GetAllResearchers()).Returns(researcherList);
            Mocker.GetMock<IImportListFactory>().Setup(c => c.All()).Returns(importLists);
            Mocker.GetMock<IRootFolderService>().Setup(c => c.All()).Returns(rootFolders);
            Mocker.GetMock<IMetadataProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Subject.Delete(1);

            Mocker.GetMock<IMetadataProfileRepository>().Verify(c => c.Delete(1), Times.Once());
        }
    }
}
