using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Update;

namespace NzbDrone.Core.Test.UpdateTests
{
    // Scholarr has no update server yet: the update check must never make a network request.
    [TestFixture]
    public class UpdatePackageProviderFixture : CoreTest<UpdatePackageProvider>
    {
        [TestCase("develop")]
        [TestCase("master")]
        public void should_not_report_an_available_update(string branch)
        {
            Subject.GetLatestUpdate(branch, new Version(0, 1)).Should().BeNull();
        }

        [Test]
        public void should_not_report_recent_updates()
        {
            Subject.GetRecentUpdates("develop", new Version(0, 1), new Version(0, 0, 1)).Should().BeEmpty();
        }

        [Test]
        public void should_not_make_http_requests()
        {
            Subject.GetLatestUpdate("develop", new Version(0, 1));
            Subject.GetRecentUpdates("develop", new Version(0, 1));

            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }
    }
}
