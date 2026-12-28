using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Organizer;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class MoveResearcherServiceFixture : CoreTest<MoveResearcherService>
    {
        private Researcher _researcher;
        private MoveResearcherCommand _command;
        private BulkMoveResearcherCommand _bulkCommand;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>
                .CreateNew()
                .Build();

            _command = new MoveResearcherCommand
            {
                ResearcherId = 1,
                SourcePath = @"C:\Test\Music\Author".AsOsAgnostic(),
                DestinationPath = @"C:\Test\Music2\Author".AsOsAgnostic()
            };

            _bulkCommand = new BulkMoveResearcherCommand
            {
                Researcher = new List<BulkMoveResearcher>
                {
                    new BulkMoveResearcher
                    {
                        ResearcherId = 1,
                        SourcePath = @"C:\Test\Music\Author".AsOsAgnostic()
                    }
                },
                DestinationRootFolder = @"C:\Test\Music2".AsOsAgnostic()
            };

            Mocker.GetMock<IResearcherService>()
                .Setup(s => s.GetResearcher(It.IsAny<int>()))
                .Returns(_researcher);

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.FolderExists(It.IsAny<string>()))
                .Returns(true);
        }

        private void GivenFailedMove()
        {
            Mocker.GetMock<IDiskTransferService>()
                .Setup(s => s.TransferFolder(It.IsAny<string>(), It.IsAny<string>(), TransferMode.Move))
                .Throws<IOException>();
        }

        [Test]
        public void should_log_error_when_move_throws_an_exception()
        {
            GivenFailedMove();

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_revert_researcher_path_on_error()
        {
            GivenFailedMove();

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);

            Mocker.GetMock<IResearcherService>()
                .Verify(v => v.UpdateResearcher(It.IsAny<Researcher>()), Times.Once());
        }

        [Test]
        public void should_use_destination_path()
        {
            Subject.Execute(_command);

            Mocker.GetMock<IDiskTransferService>()
                .Verify(
                    v => v.TransferFolder(_command.SourcePath,
                                          _command.DestinationPath,
                                          TransferMode.Move),
                    Times.Once());

            Mocker.GetMock<IBuildFileNames>()
                .Verify(v => v.GetResearcherFolder(It.IsAny<Researcher>(), null), Times.Never());
        }

        [Test]
        public void should_build_new_path_when_root_folder_is_provided()
        {
            var researcherFolder = "Author";
            var expectedPath = Path.Combine(_bulkCommand.DestinationRootFolder, researcherFolder);

            Mocker.GetMock<IBuildFileNames>()
                .Setup(s => s.GetResearcherFolder(It.IsAny<Researcher>(), null))
                .Returns(researcherFolder);

            Subject.Execute(_bulkCommand);

            Mocker.GetMock<IDiskTransferService>()
                .Verify(
                    v => v.TransferFolder(_bulkCommand.Researcher.First().SourcePath,
                                          expectedPath,
                                          TransferMode.Move),
                    Times.Once());
        }

        [Test]
        public void should_skip_researcher_folder_if_it_does_not_exist()
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.FolderExists(It.IsAny<string>()))
                .Returns(false);

            Subject.Execute(_command);

            Mocker.GetMock<IDiskTransferService>()
                .Verify(
                    v => v.TransferFolder(_command.SourcePath,
                        _command.DestinationPath,
                        TransferMode.Move), Times.Never());

            Mocker.GetMock<IBuildFileNames>()
                .Verify(v => v.GetResearcherFolder(It.IsAny<Researcher>(), null), Times.Never());
        }
    }
}
