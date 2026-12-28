using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.WorkImport.Manual;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Update.Commands;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.Messaging.Commands
{
    [TestFixture]
    public class CommandEqualityComparerFixture
    {
        private string GivenRandomPath()
        {
            return Path.Combine(@"C:\Tesst\", Guid.NewGuid().ToString()).AsOsAgnostic();
        }

        [Test]
        public void should_return_true_when_there_are_no_properties()
        {
            var command1 = new DownloadedWorksScanCommand();
            var command2 = new DownloadedWorksScanCommand();

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_single_property_matches()
        {
            var command1 = new WorkSearchCommand { WorkIds = new List<int> { 1 } };
            var command2 = new WorkSearchCommand { WorkIds = new List<int> { 1 } };

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_single_property_doesnt_match()
        {
            var command1 = new WorkSearchCommand { WorkIds = new List<int> { 1 } };
            var command2 = new WorkSearchCommand { WorkIds = new List<int> { 2 } };

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_only_one_has_properties()
        {
            var command1 = new ResearcherSearchCommand();
            var command2 = new ResearcherSearchCommand { ResearcherId = 2 };

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_only_one_has_null_property()
        {
            var command1 = new WorkSearchCommand(null);
            var command2 = new WorkSearchCommand(new List<int>());

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_commands_are_diffrent_types()
        {
            CommandEqualityComparer.Instance.Equals(new RssSyncCommand(), new ApplicationUpdateCommand()).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_commands_list_are_different_lengths()
        {
            var command1 = new WorkSearchCommand { WorkIds = new List<int> { 1 } };
            var command2 = new WorkSearchCommand { WorkIds = new List<int> { 1, 2 } };

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_commands_list_dont_match()
        {
            var command1 = new WorkSearchCommand { WorkIds = new List<int> { 1 } };
            var command2 = new WorkSearchCommand { WorkIds = new List<int> { 2 } };

            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_commands_list_for_non_primitive_type_match()
        {
            var files1 = Builder<ManualImportFile>.CreateListOfSize(2)
                .All()
                .With(m => m.Path = GivenRandomPath())
                .Build()
                .ToList();
            var files2 = files1.JsonClone();
            var command1 = new ManualImportCommand { Files = files1 };
            var command2 = new ManualImportCommand { Files = files2 };
            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_commands_list_for_non_primitive_type_dont_match()
        {
            var files1 = Builder<ManualImportFile>.CreateListOfSize(2)
                .All()
                .With(m => m.Path = GivenRandomPath())
                .Build()
                .ToList();
            var files2 = Builder<ManualImportFile>.CreateListOfSize(2)
                .All()
                .With(m => m.Path = GivenRandomPath())
                .Build()
                .ToList();
            var command1 = new ManualImportCommand { Files = files1 };
            var command2 = new ManualImportCommand { Files = files2 };
            CommandEqualityComparer.Instance.Equals(command1, command2).Should().BeFalse();
        }
    }
}
