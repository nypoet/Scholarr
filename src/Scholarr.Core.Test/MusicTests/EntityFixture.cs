using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AutoFixture;
using Equ;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class EntityFixture : LoggingTest
    {
        private Fixture _fixture = new Fixture();

        private static bool IsNotMarkedAsIgnore(PropertyInfo propertyInfo)
        {
            return !propertyInfo.GetCustomAttributes(typeof(MemberwiseEqualityIgnoreAttribute), true).Any();
        }

        public class EqualityPropertySource<T>
        {
            public static IEnumerable TestCases
            {
                get
                {
                    foreach (var property in typeof(T).GetProperties().Where(x => x.CanRead && x.CanWrite && IsNotMarkedAsIgnore(x)))
                    {
                        yield return new TestCaseData(property).SetName($"{{m}}_{property.Name}");
                    }
                }
            }
        }

        public class IgnoredPropertySource<T>
        {
            public static IEnumerable TestCases
            {
                get
                {
                    foreach (var property in typeof(T).GetProperties().Where(x => x.CanRead && x.CanWrite && !IsNotMarkedAsIgnore(x)))
                    {
                        yield return new TestCaseData(property).SetName($"{{m}}_{property.Name}");
                    }
                }
            }
        }

        [Test]
        public void two_equivalent_researcher_metadata_should_be_equal()
        {
            var item1 = _fixture.Create<ResearcherMetadata>();
            var item2 = item1.JsonClone();

            item1.Should().NotBeSameAs(item2);
            item1.Should().Be(item2);
        }

        [Test]
        [TestCaseSource(typeof(EqualityPropertySource<ResearcherMetadata>), "TestCases")]
        public void two_different_researcher_metadata_should_not_be_equal(PropertyInfo prop)
        {
            var item1 = _fixture.Create<ResearcherMetadata>();
            var item2 = item1.JsonClone();
            var different = _fixture.Create<ResearcherMetadata>();

            // make item2 different in the property under consideration
            var differentEntry = prop.GetValue(different);
            prop.SetValue(item2, differentEntry);

            item1.Should().NotBeSameAs(item2);
            item1.Should().NotBe(item2);
        }

        [Test]
        public void metadata_and_db_fields_should_replicate_researcher_metadata()
        {
            var item1 = _fixture.Create<ResearcherMetadata>();
            var item2 = _fixture.Create<ResearcherMetadata>();

            item1.Should().NotBe(item2);

            item1.UseMetadataFrom(item2);
            item1.UseDbFieldsFrom(item2);
            item1.Should().Be(item2);
        }

        private Work GivenWork()
        {
            return _fixture.Build<Work>()
                .Without(x => x.ResearcherMetadata)
                .Without(x => x.Researcher)
                .Without(x => x.ResearcherId)
                .Without(x => x.WorkAuthors)
                .Create();
        }

        [Test]
        public void two_equivalent_works_should_be_equal()
        {
            var item1 = GivenWork();
            var item2 = item1.JsonClone();

            item1.Should().NotBeSameAs(item2);
            item1.Should().Be(item2);
        }

        [Test]
        [TestCaseSource(typeof(EqualityPropertySource<Work>), "TestCases")]
        public void two_different_works_should_not_be_equal(PropertyInfo prop)
        {
            var item1 = GivenWork();
            var item2 = item1.JsonClone();
            var different = GivenWork();

            // make item2 different in the property under consideration
            if (prop.PropertyType == typeof(bool))
            {
                prop.SetValue(item2, !(bool)prop.GetValue(item1));
            }
            else
            {
                prop.SetValue(item2, prop.GetValue(different));
            }

            item1.Should().NotBeSameAs(item2);
            item1.Should().NotBe(item2);
        }

        [Test]
        public void metadata_and_db_fields_should_replicate_work()
        {
            var item1 = GivenWork();
            var item2 = GivenWork();

            item1.Should().NotBe(item2);

            item1.UseMetadataFrom(item2);
            item1.UseDbFieldsFrom(item2);
            item1.Should().Be(item2);
        }

        [Test]
        public void metadata_without_authors_should_not_erase_a_works_authors()
        {
            var work = new Work { WorkAuthors = new List<WorkAuthor> { new () { Position = 1, Name = "Thaier S. Hayajneh" } } };

            work.UseMetadataFrom(new Work());
            work.UseMetadataFrom(new Work { WorkAuthors = new List<WorkAuthor>() });
            work.WorkAuthors.Value.Should().ContainSingle();

            work.UseMetadataFrom(new Work { WorkAuthors = new List<WorkAuthor> { new () { Position = 1, Name = "Bassam J. Mohd" } } });
            work.WorkAuthors.Value.Single().Name.Should().Be("Bassam J. Mohd");
        }

        private WorkVersion GivenWorkVersion()
        {
            return _fixture.Build<WorkVersion>()
                .Without(x => x.Work)
                .Without(x => x.WorkFiles)
                .Create();
        }

        [Test]
        public void two_equivalent_versions_should_be_equal()
        {
            var item1 = GivenWorkVersion();
            var item2 = item1.JsonClone();

            item1.Should().NotBeSameAs(item2);
            item1.Should().Be(item2);
        }

        [Test]
        [TestCaseSource(typeof(EqualityPropertySource<WorkVersion>), "TestCases")]
        public void two_different_versions_should_not_be_equal(PropertyInfo prop)
        {
            var item1 = GivenWorkVersion();
            var item2 = item1.JsonClone();
            var different = GivenWorkVersion();

            // make item2 different in the property under consideration
            if (prop.PropertyType == typeof(bool))
            {
                prop.SetValue(item2, !(bool)prop.GetValue(item1));
            }
            else
            {
                prop.SetValue(item2, prop.GetValue(different));
            }

            item1.Should().NotBeSameAs(item2);
            item1.Should().NotBe(item2);
        }

        [Test]
        public void metadata_and_db_fields_should_replicate_version()
        {
            var item1 = GivenWorkVersion();
            var item2 = GivenWorkVersion();

            item1.Should().NotBe(item2);

            item1.UseMetadataFrom(item2);
            item1.UseDbFieldsFrom(item2);
            item1.Should().Be(item2);
        }

        private Researcher GivenResearcher()
        {
            return _fixture.Build<Researcher>()
                .With(x => x.Metadata, new LazyLoaded<ResearcherMetadata>(_fixture.Create<ResearcherMetadata>()))
                .Without(x => x.QualityProfile)
                .Without(x => x.MetadataProfile)
                .Without(x => x.Works)
                .Without(x => x.Name)
                .Without(x => x.ForeignResearcherId)
                .Create();
        }

        [Test]
        public void two_equivalent_authors_should_be_equal()
        {
            var item1 = GivenResearcher();
            var item2 = item1.JsonClone();

            item1.Should().NotBeSameAs(item2);
            item1.Should().Be(item2);
        }

        [Test]
        [TestCaseSource(typeof(EqualityPropertySource<Researcher>), "TestCases")]
        public void two_different_authors_should_not_be_equal(PropertyInfo prop)
        {
            var item1 = GivenResearcher();
            var item2 = item1.JsonClone();
            var different = GivenResearcher();

            // make item2 different in the property under consideration
            if (prop.PropertyType == typeof(bool))
            {
                prop.SetValue(item2, !(bool)prop.GetValue(item1));
            }
            else
            {
                prop.SetValue(item2, prop.GetValue(different));
            }

            item1.Should().NotBeSameAs(item2);
            item1.Should().NotBe(item2);
        }

        [Test]
        public void metadata_and_db_fields_should_replicate_researcher()
        {
            var item1 = GivenResearcher();
            var item2 = GivenResearcher();

            item1.Should().NotBe(item2);

            item1.UseMetadataFrom(item2);
            item1.UseDbFieldsFrom(item2);
            item1.Should().Be(item2);
        }
    }
}
