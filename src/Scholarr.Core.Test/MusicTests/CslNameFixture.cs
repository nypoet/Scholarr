using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books.Citations;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class CslNameFixture
    {
        [TestCase("Thaier S. Hayajneh", "Hayajneh", "Thaier S.", null)]
        [TestCase("Md Zakirul Alam Bhuiyan", "Bhuiyan", "Md Zakirul Alam", null)]
        [TestCase("Haziza, David", "Haziza", "David", null)]
        [TestCase("Horner, David, Dave", "Horner", "David", null)]
        [TestCase("Rolando de Santiago", "de Santiago", "Rolando", null)]
        [TestCase("Ludwig van der Berg", "van der Berg", "Ludwig", null)]
        [TestCase("John Smith Jr.", "Smith", "John", "Jr.")]
        [TestCase("John Smith, Jr.", "Smith", "John", "Jr.")]
        [TestCase("Smith, John, III", "Smith", "John", "III")]
        [TestCase("  Terence   Tao ", "Tao", "Terence", null)]
        public void should_split_a_name(string name, string family, string given, string suffix)
        {
            CslName.From(name).Should().BeEquivalentTo(new { Family = family, Given = given, Suffix = suffix, Literal = (string)null });
        }

        [TestCase("The LIGO Scientific Collaboration")]
        [TestCase("Polymath Group, Oxford")]
        [TestCase("Plato")]
        public void should_keep_a_group_or_single_word_whole(string name)
        {
            CslName.From(name).Should().BeEquivalentTo(new { Family = (string)null, Given = (string)null, Literal = name });
        }
    }
}
