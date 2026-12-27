using System;
using System.Collections;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Exceptions;
using NzbDrone.Host;

namespace NzbDrone.App.Test
{
    [TestFixture]
    public class RenamedSettingsFixture
    {
        [TestCase("Readarr__Server__Port", "Readarr__Server__Port is now Scholarr__Server__Port")]
        [TestCase("READARR__POSTGRES__HOST", "READARR__POSTGRES__HOST is now Scholarr__POSTGRES__HOST")]
        [TestCase("Readarr:Auth:ApiKey", "Readarr:Auth:ApiKey is now Scholarr:Auth:ApiKey")]
        public void should_refuse_an_old_name_and_say_the_new_one(string name, string expected)
        {
            Action check = () => RenamedSettings.EnsureNoneAreSet(new Hashtable { { name, "secret-value" } });

            var message = check.Should().Throw<ScholarrStartupException>().Which.Message;

            message.Should().Contain(expected);
            message.Should().NotContain("secret-value");
        }

        [Test]
        public void should_accept_new_names_and_unrelated_ones()
        {
            var environment = new Hashtable
            {
                { "Scholarr__Server__Port", "7979" },
                { "READARR_TESTS_LOG_OUTPUT", "File" },
                { "PATH", "/usr/bin" }
            };

            Action check = () => RenamedSettings.EnsureNoneAreSet(environment);

            check.Should().NotThrow();
        }
    }
}
