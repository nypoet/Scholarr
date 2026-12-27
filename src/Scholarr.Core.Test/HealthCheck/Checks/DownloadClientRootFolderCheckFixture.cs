using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Download;
using Scholarr.Core.Download.Clients;
using Scholarr.Core.HealthCheck.Checks;
using Scholarr.Core.Localization;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class DownloadClientRootFolderCheckFixture : CoreTest<DownloadClientRootFolderCheck>
    {
        private readonly string _downloadRootPath = @"c:\Test".AsOsAgnostic();

        private DownloadClientInfo _clientStatus;
        private Mock<IDownloadClient> _downloadClient;

        private static Exception[] DownloadClientExceptions =
        {
            new DownloadClientUnavailableException("error"),
            new DownloadClientAuthenticationException("error"),
            new DownloadClientException("error")
        };

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                  .Returns("Some Warning Message");

            _clientStatus = new DownloadClientInfo
            {
                IsLocalhost = true,
                OutputRootFolders = new List<OsPath> { new OsPath(_downloadRootPath) }
            };

            _downloadClient = Mocker.GetMock<IDownloadClient>();
            _downloadClient.Setup(s => s.Definition)
                .Returns(new DownloadClientDefinition { Name = "Test" });

            _downloadClient.Setup(s => s.GetStatus())
                .Returns(_clientStatus);

            Mocker.GetMock<IProvideDownloadClient>()
                  .Setup(s => s.GetDownloadClients(It.IsAny<bool>()))
                  .Returns(new IDownloadClient[] { _downloadClient.Object });

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FolderExists(It.IsAny<string>()))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(x => x.FolderWritable(It.IsAny<string>()))
                  .Returns(true);
        }

        private void GivenRootFolder(string folder)
        {
            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.All())
                  .Returns(new List<RootFolder> { new RootFolder { Path = folder.AsOsAgnostic() } });
        }

        [Test]
        public void should_return_downloads_in_root_folder_if_downloading_to_root_folder()
        {
            GivenRootFolder(_downloadRootPath);

            Subject.Check().ShouldBeWarning(wikiFragment: "downloads-in-root-folder");
        }

        [Test]
        public void should_return_ok_if_not_downloading_to_root_folder()
        {
            var rootFolderPath = "c:\\Test2".AsOsAgnostic();

            GivenRootFolder(rootFolderPath);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        [TestCaseSource("DownloadClientExceptions")]
        public void should_return_ok_if_client_throws_downloadclientexception(Exception ex)
        {
            _downloadClient.Setup(s => s.GetStatus())
                .Throws(ex);

            Subject.Check().ShouldBeOk();

            ExceptionVerification.ExpectedErrors(0);
        }
    }
}
