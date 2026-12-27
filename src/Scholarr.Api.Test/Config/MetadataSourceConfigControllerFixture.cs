using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.Config;
using Scholarr.Core.Configuration;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Http.REST;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Config
{
    [TestFixture]
    public class MetadataSourceConfigControllerFixture : TestBase<MetadataSourceConfigControllerFixture.TestableController>
    {
        private Dictionary<string, object> _saved;

        [SetUp]
        public void Setup()
        {
            _saved = null;

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-openalex-key");
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.MetadataContactEmail).Returns("scholarr@example.org");
            Mocker.GetMock<IConfigFileProvider>()
                .Setup(c => c.SaveConfigDictionary(It.IsAny<Dictionary<string, object>>()))
                .Callback<Dictionary<string, object>>(d => _saved = d);
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.Current).Returns(new OpenAlexBudgetStatus { Limit = 10000, Remaining = 9804 });
        }

        private static MetadataSourceConfigResource Resource(string key, string email = "scholarr@example.org") =>
            new () { Id = 1, OpenAlexApiKey = key, MetadataContactEmail = email };

        [Test]
        public void should_never_send_the_key_back()
        {
            var resource = Subject.GetMetadataSourceConfig();

            resource.OpenAlexApiKey.Should().Be(MetadataSourceConfigController.HiddenKey);
            resource.MetadataContactEmail.Should().Be("scholarr@example.org");
            resource.OpenAlexBudget.Remaining.Should().Be(9804);

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns(string.Empty);

            Subject.GetMetadataSourceConfig().OpenAlexApiKey.Should().BeEmpty();
        }

        [Test]
        public void hidden_key_should_leave_the_key_unchanged()
        {
            Subject.SaveMetadataSourceConfig(Resource(MetadataSourceConfigController.HiddenKey, " new@example.org "));

            _saved.Should().NotContainKey("OpenAlexApiKey");
            _saved["MetadataContactEmail"].Should().Be("new@example.org");
        }

        [TestCase(" new-key ", "new-key")]
        [TestCase("", "")]
        [TestCase(null, "")]
        public void should_save_a_new_or_empty_key(string key, string expected)
        {
            Subject.SaveMetadataSourceConfig(Resource(key));

            _saved["OpenAlexApiKey"].Should().Be(expected);
        }

        [TestCase("scholarr@example.org", true)]
        [TestCase("", true)]
        [TestCase("not an email", false)]
        public void should_check_the_contact_email(string email, bool valid)
        {
            Subject.Validator.Validate(Resource("key", email)).IsValid.Should().Be(valid);
        }

        [TestCase("abc123XYZ", true)]
        [TestCase("", true)]
        [TestCase("two words", false)]
        [TestCase("a<b", false)]
        public void should_check_the_key(string key, bool valid)
        {
            Subject.Validator.Validate(Resource(key)).IsValid.Should().Be(valid);
        }

        // #79: dollars of prepaid OpenAlex credit a day, never negative
        [Test]
        public void should_send_and_save_the_prepaid_cap()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexPrepaidCapUsd).Returns(0.5m);
            Subject.GetMetadataSourceConfig().OpenAlexPrepaidCapUsd.Should().Be(0.5m);

            var resource = Resource(MetadataSourceConfigController.HiddenKey);
            resource.OpenAlexPrepaidCapUsd = 1.25m;
            Subject.SaveMetadataSourceConfig(resource);

            _saved["OpenAlexPrepaidCapUsd"].Should().Be("1.25");
        }

        [TestCase(0, true)]
        [TestCase(2.5, true)]
        [TestCase(-1, false)]
        public void should_check_the_prepaid_cap(decimal cap, bool valid)
        {
            var resource = Resource("key");
            resource.OpenAlexPrepaidCapUsd = cap;

            Subject.Validator.Validate(resource).IsValid.Should().Be(valid);
        }

        // #80: the Wiley token is hidden like the OpenAlex key
        [Test]
        public void should_never_send_the_wiley_token_back()
        {
            Subject.GetMetadataSourceConfig().WileyTdmToken.Should().BeEmpty();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.WileyTdmToken).Returns("test-wiley-token");

            Subject.GetMetadataSourceConfig().WileyTdmToken.Should().Be(MetadataSourceConfigController.HiddenKey);
        }

        [Test]
        public void should_save_a_new_wiley_token_and_keep_a_hidden_one()
        {
            var resource = Resource(MetadataSourceConfigController.HiddenKey);
            resource.WileyTdmToken = MetadataSourceConfigController.HiddenKey;
            Subject.SaveMetadataSourceConfig(resource);

            _saved.Should().NotContainKey("WileyTdmToken");

            resource.WileyTdmToken = " new-wiley-token ";
            Subject.SaveMetadataSourceConfig(resource);

            _saved["WileyTdmToken"].Should().Be("new-wiley-token");
        }

        // #84: the closed-access switch
        [Test]
        public void should_send_and_save_the_closed_access_switch()
        {
            Subject.GetMetadataSourceConfig().WileyTdmClosedAccess.Should().BeFalse();
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.WileyTdmClosedAccess).Returns(true);
            Subject.GetMetadataSourceConfig().WileyTdmClosedAccess.Should().BeTrue();

            var resource = Resource(MetadataSourceConfigController.HiddenKey);
            resource.WileyTdmClosedAccess = true;
            Subject.SaveMetadataSourceConfig(resource);

            _saved["WileyTdmClosedAccess"].Should().Be(true);
        }

        [TestCase("a1b2-c3d4", true)]
        [TestCase("two words", false)]
        public void should_check_the_wiley_token(string token, bool valid)
        {
            var resource = Resource("key");
            resource.WileyTdmToken = token;

            Subject.Validator.Validate(resource).IsValid.Should().Be(valid);
        }

        public class TestableController : MetadataSourceConfigController
        {
            public TestableController(IConfigFileProvider configFileProvider, IOpenAlexBudget budget)
                : base(configFileProvider, budget)
            {
            }

            public ResourceValidator<MetadataSourceConfigResource> Validator => SharedValidator;
        }
    }
}
