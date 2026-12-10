using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests
{
    // A preprint's revision is its arXiv version, not a proper; shown only when known (#70)
    [TestFixture]
    public class NotificationQualityTextFixture : CoreTest
    {
        [TestCase(5, 3, "Preprint PDF v3")]
        [TestCase(5, 1, "Preprint PDF v1")]
        [TestCase(5, 0, "Preprint PDF")]
        [TestCase(7, 1, "Published version PDF")]
        [TestCase(7, 2, "Published version PDF Proper")]
        public void should_name_the_quality(int quality, int revision, string expected)
        {
            var model = new QualityModel(Quality.FindById(quality), new Revision(version: revision));

            NotificationService.QualityText(model).Should().Be(expected);
        }
    }
}
