using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using FluentAssertions;
using NUnit.Framework;

namespace Scholarr.Common.Test.InstrumentationTests
{
    // Scholarr must not send error reports or analytics to any outside service.
    // These tests fail if the Sentry SDK comes back as a dependency of any app assembly.
    [TestFixture]
    public class NoRemoteErrorReportingFixture
    {
        private static IEnumerable<string> AppAssemblies()
        {
            return Directory.GetFiles(TestContext.CurrentContext.TestDirectory, "Scholarr.*.dll")
                            .Where(f => !Path.GetFileName(f).Contains(".Test", StringComparison.OrdinalIgnoreCase));
        }

        private static IEnumerable<string> ReferencedAssemblyNames(string path)
        {
            using var stream = File.OpenRead(path);
            using var peReader = new PEReader(stream);
            var reader = peReader.GetMetadataReader();

            return reader.AssemblyReferences
                         .Select(h => reader.GetString(reader.GetAssemblyReference(h).Name))
                         .ToList();
        }

        [Test]
        public void should_find_app_assemblies_to_check()
        {
            AppAssemblies().Select(Path.GetFileName).Should().Contain("Scholarr.Common.dll");
        }

        [Test]
        public void no_app_assembly_should_reference_sentry()
        {
            var offenders = AppAssemblies()
                .SelectMany(a => ReferencedAssemblyNames(a)
                    .Where(r => r.StartsWith("Sentry", StringComparison.OrdinalIgnoreCase))
                    .Select(r => $"{Path.GetFileName(a)} -> {r}"))
                .ToList();

            offenders.Should().BeEmpty();
        }

        [Test]
        public void sentry_sdk_should_not_be_shipped()
        {
            Directory.GetFiles(TestContext.CurrentContext.TestDirectory, "Sentry*.dll").Should().BeEmpty();
        }
    }
}
