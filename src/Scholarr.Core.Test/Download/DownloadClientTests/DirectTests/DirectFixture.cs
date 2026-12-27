using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Core.Books;
using Scholarr.Core.Download;
using Scholarr.Core.Download.Clients.Direct;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Download.DownloadClientTests.DirectTests
{
    [TestFixture]
    public class DirectFixture : CoreTest<Direct>
    {
        private const string Url = "https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf";
        private string _root;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.AppDataFolder).Returns(TempFolder);
            _root = Path.Combine(TempFolder, "downloads");

            Subject.Definition = new DownloadClientDefinition { Id = 2, Name = "Direct", Settings = new DirectSettings() };

            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W2805383889")).Returns(new Work { Id = 805 });
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(805)).Returns(new List<WorkVersion>
            {
                new WorkVersion { Id = 1, PdfUrl = "https://arxiv.org/pdf/1801.00001v1" },
                new WorkVersion { Id = 2, PdfUrl = Url }
            });
        }

        private void GivenItems(params DirectDownload[] items)
        {
            Mocker.GetMock<IDirectDownloadService>().Setup(s => s.GetItems(It.IsAny<string>())).Returns(items.ToList());
        }

        [Test]
        public void should_default_to_downloads_in_the_data_folder()
        {
            Subject.Folder.Should().Be(_root);

            Subject.Definition.Settings = new DirectSettings { DownloadFolder = "/data/papers" };
            Subject.Folder.Should().Be("/data/papers");
        }

        [Test]
        public void status_should_create_a_missing_default_folder()
        {
            Subject.GetStatus().OutputRootFolders.Single().FullPath.Should().Be(_root);

            Mocker.GetMock<IDiskProvider>().Verify(d => d.EnsureFolder(_root), Times.Once());
        }

        [Test]
        public void status_should_create_a_missing_custom_folder()
        {
            Subject.Definition.Settings = new DirectSettings { DownloadFolder = "/data/papers" };

            Subject.GetStatus().OutputRootFolders.Single().FullPath.Should().Be("/data/papers");

            Mocker.GetMock<IDiskProvider>().Verify(d => d.EnsureFolder("/data/papers"), Times.Once());
        }

        [Test]
        public void status_should_still_name_a_folder_it_cannot_create()
        {
            Mocker.GetMock<IDiskProvider>().Setup(d => d.EnsureFolder(_root)).Throws(new UnauthorizedAccessException("denied"));

            Subject.GetStatus().OutputRootFolders.Single().FullPath.Should().Be(_root);
        }

        [Test]
        public void download_should_queue_the_release_link_with_its_work()
        {
            var remoteWork = new RemoteWork
            {
                Release = new ReleaseInfo { Title = "Hayajneh - Healthcare (2018) [Published Version, link.springer.com] PDF", DownloadUrl = Url },
                ParsedBookInfo = new ParsedWorkInfo { ForeignBookId = "W2805383889" },
                Books = new List<Work> { new Work { ForeignBookId = "W2805383889" } }
            };

            Mocker.GetMock<IDirectDownloadService>()
                .Setup(s => s.Enqueue(_root, remoteWork.Release.Title, Url, "W2805383889", true, false, It.IsAny<MdpiSource>(), It.IsAny<bool>()))
                .Returns("direct-1");

            Subject.Download(remoteWork, null).GetAwaiter().GetResult().Should().Be("direct-1");
            Subject.Protocol.Should().Be(DownloadProtocol.Direct);
        }

        // #69: OpenAlex's cached copy is on by default and can be turned off
        [TestCase(true)]
        [TestCase(false)]
        public void download_should_pass_the_cached_copy_setting(bool useCachedCopy)
        {
            Subject.Definition.Settings = new DirectSettings { UseOpenAlexCachedCopy = useCachedCopy };
            new DirectSettings().UseOpenAlexCachedCopy.Should().BeTrue();

            var remoteWork = new RemoteWork
            {
                Release = new ReleaseInfo { Title = "Hayajneh - Healthcare (2018) [Published Version, link.springer.com] PDF", DownloadUrl = Url },
                Books = new List<Work> { new Work { ForeignBookId = "W2805383889" } }
            };

            Subject.Download(remoteWork, null).GetAwaiter().GetResult();

            Mocker.GetMock<IDirectDownloadService>()
                .Verify(s => s.Enqueue(_root, remoteWork.Release.Title, Url, "W2805383889", useCachedCopy, false, It.IsAny<MdpiSource>(), It.IsAny<bool>()), Times.Once());
        }

        // #76: plain http is off by default and can be turned on
        [Test]
        public void download_should_pass_the_plain_http_setting()
        {
            new DirectSettings().AllowPlainHttp.Should().BeFalse();
            Subject.Definition.Settings = new DirectSettings { UseOpenAlexCachedCopy = true, AllowPlainHttp = true };

            var remoteWork = new RemoteWork
            {
                Release = new ReleaseInfo { Title = "Hayajneh - Healthcare (2018) [Published Version, link.springer.com] PDF", DownloadUrl = Url },
                Books = new List<Work> { new Work { ForeignBookId = "W2805383889" } }
            };

            Subject.Download(remoteWork, null).GetAwaiter().GetResult();

            Mocker.GetMock<IDirectDownloadService>()
                .Verify(s => s.Enqueue(_root, remoteWork.Release.Title, Url, "W2805383889", true, true, It.IsAny<MdpiSource>(), It.IsAny<bool>()), Times.Once());
        }

        // #77: MDPI's file server is on by default, with the work's DOI and the copy's journal
        [TestCase(true)]
        [TestCase(false)]
        public void download_should_pass_the_mdpi_setting_with_doi_and_journal(bool useMdpi)
        {
            new DirectSettings().UseMdpiFileServer.Should().BeTrue();
            Subject.Definition.Settings = new DirectSettings { UseOpenAlexCachedCopy = true, UseMdpiFileServer = useMdpi };

            var remoteWork = new RemoteWork
            {
                Release = new ReleaseInfo { Title = "Hayajneh - Sensors (2019) [Published Version, www.mdpi.com] PDF", DownloadUrl = Url, Origin = "Journal of Sensor and Actuator Networks" },
                Books = new List<Work> { new Work { ForeignBookId = "W2805383889", Doi = "10.3390/jsan8030042" } }
            };

            Subject.Download(remoteWork, null).GetAwaiter().GetResult();

            Mocker.GetMock<IDirectDownloadService>()
                .Verify(s => s.Enqueue(_root, remoteWork.Release.Title, Url, "W2805383889", true, false, It.Is<MdpiSource>(m => useMdpi ? m.Doi == "10.3390/jsan8030042" && m.Journal == "Journal of Sensor and Actuator Networks" : m == null), It.IsAny<bool>()), Times.Once());
        }

        // #78: Crossref text-mining links are on by default and can be turned off
        [TestCase(true)]
        [TestCase(false)]
        public void download_should_pass_the_crossref_setting(bool useCrossref)
        {
            new DirectSettings().UseCrossrefLinks.Should().BeTrue();
            Subject.Definition.Settings = new DirectSettings { UseOpenAlexCachedCopy = true, UseCrossrefLinks = useCrossref };

            var remoteWork = new RemoteWork
            {
                Release = new ReleaseInfo { Title = "Hayajneh - Healthcare (2018) [Published Version, link.springer.com] PDF", DownloadUrl = Url },
                Books = new List<Work> { new Work { ForeignBookId = "W2805383889" } }
            };

            Subject.Download(remoteWork, null).GetAwaiter().GetResult();

            Mocker.GetMock<IDirectDownloadService>()
                .Verify(s => s.Enqueue(_root, remoteWork.Release.Title, Url, "W2805383889", true, false, It.IsAny<MdpiSource>(), useCrossref), Times.Once());
        }

        [Test]
        public void finished_download_should_name_the_copy_it_came_from()
        {
            GivenItems(new DirectDownload { Id = "direct-1", Title = "T", Url = Url, ForeignBookId = "W2805383889", Folder = Path.Combine(_root, "direct-1"), Status = DownloadItemStatus.Completed, Size = 14 });

            var item = Subject.GetItems().Single();

            item.DownloadId.Should().Be("direct-1");
            item.EditionId.Should().Be(2);
            item.OutputPath.FullPath.Should().Be(Path.Combine(_root, "direct-1"));
            item.RemainingSize.Should().Be(0);
            item.CanBeRemoved.Should().BeTrue();
            item.CanMoveFiles.Should().BeTrue();
            item.DownloadClientInfo.Protocol.Should().Be(DownloadProtocol.Direct);
        }

        // #84: a Wiley API offer is the work's published version
        [Test]
        public void finished_wiley_download_should_name_the_published_version()
        {
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(805)).Returns(new List<WorkVersion>
            {
                new WorkVersion { Id = 1, VersionType = VersionType.Preprint, PdfUrl = "https://arxiv.org/pdf/1801.00001v1" },
                new WorkVersion { Id = 3, VersionType = VersionType.Published },
                new WorkVersion { Id = 4, VersionType = VersionType.Published, Monitored = true }
            });
            GivenItems(new DirectDownload { Id = "direct-1", Title = "T", Url = WileyTdm.ApiLink("10.1002/sec.1479"), ForeignBookId = "W2805383889", Folder = Path.Combine(_root, "direct-1"), Status = DownloadItemStatus.Completed, Size = 14 });

            Subject.GetItems().Single().EditionId.Should().Be(4);
        }

        [Test]
        public void running_download_should_not_be_removable_or_imported()
        {
            GivenItems(new DirectDownload { Id = "direct-1", Title = "T", Url = Url, ForeignBookId = "W2805383889", Folder = Path.Combine(_root, "direct-1"), Status = DownloadItemStatus.Downloading });

            var item = Subject.GetItems().Single();

            item.Status.Should().Be(DownloadItemStatus.Downloading);
            item.EditionId.Should().BeNull();
            item.CanBeRemoved.Should().BeFalse();
        }

        [Test]
        public void failed_download_should_carry_its_reason()
        {
            GivenItems(new DirectDownload { Id = "direct-1", Title = "T", Url = Url, Folder = Path.Combine(_root, "direct-1"), Status = DownloadItemStatus.Failed, Message = "link.springer.com did not send a PDF" });

            var item = Subject.GetItems().Single();

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("link.springer.com did not send a PDF");
        }
    }
}
