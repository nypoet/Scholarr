using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Tokens;
using UglyToad.PdfPig.Writer;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    // Writes a paper's details into a PDF by adding to its end (an incremental update, PDF 1.7, 7.5.6).
    // The original bytes stay unchanged, and a comment says how many there are, so that they can be
    // given back exactly.
    public static class PdfDetailsWriter
    {
        // How much of the end of a file ReadStamp needs
        public const int TailLength = 200;

        private const int LongestSubject = 300;
        private const string Marker = "%Scholarr-details ";

        // Near the end: which details were written, and whether they replaced the file's own or filled gaps
        private const string Stamp = "%Scholarr-from ";
        private const int StampLength = 15 + 64 + 3;

        private static readonly byte[] MarkerBytes = Encoding.ASCII.GetBytes(Marker);
        private static readonly byte[] StampBytes = Encoding.ASCII.GetBytes(Stamp);
        private static readonly Regex StampLine = new (@"%Scholarr-from ([0-9A-F]{64}) ([RF])\nstartxref\n\d+\n%%EOF\n$", RegexOptions.Compiled);
        private static readonly byte[] End = Encoding.ASCII.GetBytes("%%EOF\n");
        private static readonly Regex MarkerLine = new (@"^%Scholarr-details (\d+) ([0-9A-F]{64})\n", RegexOptions.Compiled);

        // The file with the details, or the same bytes when they are there already
        public static byte[] Write(byte[] file, PaperDetails details, bool fillGapsOnly)
        {
            // Writing again starts from the original, so files don't keep growing
            var original = Original(file) ?? file;

            using var document = PdfDocument.Open(original);
            var trailer = document.Structure.Trailer;
            var catalog = document.Structure.Catalog.CatalogDictionary;
            var previous = StartXref(original);

            CheckUsable(document, catalog, original, previous);

            var info = Resolve(document, trailer.Info) as DictionaryToken ?? new DictionaryToken(new Dictionary<NameToken, IToken>());
            var xmp = new XmpDetails(document.TryGetXmpMetadata(out var metadata) ? metadata.GetXmlBytes().ToArray() : null);

            // Both places must say the same, so a gap in one is filled from the other
            string Keep(string first, string second, string ours) => fillGapsOnly ? new[] { first, second, ours }.FirstOrDefault(v => v.IsNotNullOrWhiteSpace()) : ours;

            var infoAuthor = Read(document, info, "Author");
            var authors = string.Join("; ", details.Authors);
            var subject = Read(document, info, "Subject");

            // Some publishers put the abstract there, which says more than the name of the journal
            var isAbstract = (subject ?? xmp.Description)?.Length > LongestSubject;
            var values = new Dictionary<string, string>
            {
                { "Title", Keep(Read(document, info, "Title"), xmp.Title, details.Title) },
                { "Author", Keep(infoAuthor, string.Join("; ", xmp.Creators), authors) },
                { "Subject", isAbstract ? subject ?? xmp.Description : Keep(subject, xmp.Description, details.Subject()) },
                { "doi", Keep(Read(document, info, "doi"), xmp.Doi, details.Doi) }
            };

            foreach (var (name, value) in values.Where(v => v.Value.IsNotNullOrWhiteSpace()))
            {
                info = info.With(name, new HexToken(Convert.ToHexString(Encoding.BigEndianUnicode.GetPreamble().Concat(Encoding.BigEndianUnicode.GetBytes(value)).ToArray())));
            }

            if (xmp.IsNew)
            {
                xmp.CopyOlder(name => Read(document, info, name));
            }

            xmp.Set(new PaperDetails
            {
                Title = values["Title"],
                Authors = values["Author"] == authors ? details.Authors : new List<string> { values["Author"] },
                Journal = details.Journal,
                Publisher = details.Publisher,
                Volume = details.Volume,
                Issue = details.Issue,
                Pages = details.Pages,
                Date = details.Date,
                Doi = values["doi"],
                ArxivId = details.ArxivId
            },
            values["Subject"],
            fillGapsOnly);

            var result = Append(original, document, info, xmp.ToBytes(), previous, $"{Stamp}{Digest(details)} {(fillGapsOnly ? 'F' : 'R')}\n");

            Check(result, original, document, info);

            return IsSame(result, file) ? file : result;
        }

        // Which details Scholarr wrote into the file, from its last bytes; null when it wrote none, or
        // when another program has added to the file since
        public static (string Digest, bool FillGapsOnly)? ReadStamp(byte[] tail)
        {
            var match = StampLine.Match(Encoding.Latin1.GetString(tail));

            return match.Success ? (match.Groups[1].Value, match.Groups[2].Value == "F") : null;
        }

        public static string Digest(PaperDetails details)
        {
            return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(details)));
        }

        // Different details can give the same result, when a file keeps its own
        private static bool IsSame(byte[] one, byte[] other)
        {
            var at = one.AsSpan().LastIndexOf(StampBytes);

            return one.Length == other.Length &&
                at == other.AsSpan().LastIndexOf(StampBytes) &&
                one.AsSpan(0, at).SequenceEqual(other.AsSpan(0, at)) &&
                one.AsSpan(at + StampLength).SequenceEqual(other.AsSpan(at + StampLength));
        }

        // What a reader shows for the file now
        public static Dictionary<PdfDetailField, string> Read(byte[] file)
        {
            using var document = PdfDocument.Open(file);
            var info = Resolve(document, document.Structure.Trailer.Info) as DictionaryToken ?? new DictionaryToken(new Dictionary<NameToken, IToken>());
            var xmp = new XmpDetails(document.TryGetXmpMetadata(out var metadata) ? metadata.GetXmlBytes().ToArray() : null);

            string Value(string name, string other) => new[] { Read(document, info, name), other }.FirstOrDefault(v => v.IsNotNullOrWhiteSpace());

            return new Dictionary<PdfDetailField, string>
            {
                { PdfDetailField.Title, Value("Title", xmp.Title) },
                { PdfDetailField.WrittenBy, Value("Author", string.Join("; ", xmp.Creators)) },
                { PdfDetailField.PublishedIn, Value("Subject", xmp.Description) },
                { PdfDetailField.Doi, Value("doi", xmp.Doi) }
            };
        }

        // Whether Scholarr ever wrote into the file, even if another program has changed it since
        public static bool HasDetails(byte[] file)
        {
            return file.AsSpan().LastIndexOf(MarkerBytes) > 0;
        }

        // The file as it was before Scholarr wrote into it, or null when it didn't, or when another
        // program has changed the file since
        public static byte[] Original(byte[] file)
        {
            var at = file.AsSpan().LastIndexOf(MarkerBytes);

            if (at < 1)
            {
                return null;
            }

            var line = MarkerLine.Match(Encoding.ASCII.GetString(file, at, Math.Min(120, file.Length - at)));

            if (!line.Success || line.Groups[1].Value != (at - 1).ToString(CultureInfo.InvariantCulture) || file.AsSpan(at).IndexOf(End) != file.Length - at - End.Length)
            {
                return null;
            }

            var original = file.AsSpan(0, at - 1).ToArray();

            return Convert.ToHexString(SHA256.HashData(original)) == line.Groups[2].Value ? original : null;
        }

        private static void CheckUsable(PdfDocument document, DictionaryToken catalog, byte[] file, long previous)
        {
            if (document.IsEncrypted || document.Structure.Trailer.EncryptionToken != null)
            {
                throw new PdfDetailsException("it is encrypted");
            }

            var form = Resolve(document, catalog.TryGet(NameToken.Create("AcroForm"), out var token) ? token : null) as DictionaryToken;
            var flags = form != null && form.TryGet(NameToken.Create("SigFlags"), out var value) ? Resolve(document, value) as NumericToken : null;

            if (catalog.ContainsKey(NameToken.Create("Perms")) || (flags != null && (flags.Int & 1) == 1))
            {
                throw new PdfDetailsException("it is signed");
            }

            // PdfPig finds its way around damaged files, but an addition needs the real positions
            if (!Starts(file, 0, "%PDF-") || previous <= 0 || previous >= file.Length || !(Starts(file, previous, "xref") || Regex.IsMatch(Encoding.ASCII.GetString(file, (int)previous, (int)Math.Min(30, file.Length - previous)), @"^\d+\s+\d+\s+obj")))
            {
                throw new PdfDetailsException("its table of contents is damaged");
            }
        }

        private static byte[] Append(byte[] original, PdfDocument document, DictionaryToken info, byte[] xmp, long previous, string stamp)
        {
            var structure = document.Structure;
            var trailer = structure.Trailer;
            var catalog = structure.Catalog.CatalogDictionary;
            var next = Math.Max(trailer.Size, structure.CrossReferenceTable.ObjectOffsets.Keys.Max(k => k.ObjectNumber) + 1);
            var offsets = new SortedDictionary<long, (long Offset, int Generation)>();

            using var output = new MemoryStream();
            output.Write(original);

            void Text(string text) => output.Write(Encoding.ASCII.GetBytes(text));

            void Object(IndirectReference reference, Action body)
            {
                offsets.Add(reference.ObjectNumber, (output.Position, reference.Generation));
                Text($"{reference.ObjectNumber} {reference.Generation} obj\n");
                body();
                Text("\nendobj\n");
            }

            Text($"\n{Marker}{original.Length} {Convert.ToHexString(SHA256.HashData(original))}\n");

            IndirectReference metadataAt;

            if (catalog.TryGet(NameToken.Create("Metadata"), out var token) && token is IndirectReferenceToken old)
            {
                metadataAt = old.Data;
            }
            else
            {
                metadataAt = new IndirectReference(next++, 0);
                Object(trailer.Root, () => WriteToken(catalog.With("Metadata", new IndirectReferenceToken(metadataAt)), output));
            }

            var infoAt = trailer.Info is IndirectReferenceToken reference ? reference.Data : new IndirectReference(next++, 0);

            Object(infoAt, () => WriteToken(info, output));
            Object(metadataAt, () =>
            {
                Text($"<< /Type /Metadata /Subtype /XML /Length {xmp.Length} >>\nstream\n");
                output.Write(xmp);
                Text("\nendstream");
            });

            var start = output.Position;
            var isTable = Starts(original, previous, "xref");

            if (!isTable)
            {
                // Files with a table of contents in a stream need another one like it
                offsets.Add(next, (start, 0));
                next++;
            }

            var ids = trailer.Identifier?.Select(i => i is HexToken hex ? hex.Bytes.ToArray() : ((StringToken)i).GetBytes()).ToList();
            var id = ids?.Count == 2 ? $" /ID [<{Convert.ToHexString(ids[0])}> <{Convert.ToHexString(MD5.HashData(output.ToArray()))}>]" : string.Empty;
            var entries = $"/Size {next} /Root {trailer.Root.ObjectNumber} {trailer.Root.Generation} R /Info {infoAt.ObjectNumber} {infoAt.Generation} R /Prev {previous}{id}";

            if (isTable)
            {
                Text("xref\n");

                foreach (var (number, (offset, generation)) in offsets)
                {
                    Text($"{number} 1\n{offset:0000000000} {generation:00000} n \n");
                }

                Text($"trailer\n<< {entries} >>\n");
            }
            else
            {
                var rows = offsets.Values.SelectMany(o => new byte[] { 1, (byte)(o.Offset >> 24), (byte)(o.Offset >> 16), (byte)(o.Offset >> 8), (byte)o.Offset, (byte)(o.Generation >> 8), (byte)o.Generation }).ToArray();

                Text($"{next - 1} 0 obj\n<< /Type /XRef /W [1 4 2] /Index [{string.Join(" ", offsets.Keys.Select(k => $"{k} 1"))}] {entries} /Length {rows.Length} >>\nstream\n");
                output.Write(rows);
                Text("\nendstream\nendobj\n");
            }

            Text(stamp);
            Text($"startxref\n{start}\n");
            output.Write(End);

            return output.ToArray();
        }

        // Nothing is kept unless the result opens, with the same pages and everything else in place
        private static void Check(byte[] result, byte[] original, PdfDocument before, DictionaryToken info)
        {
            using var after = PdfDocument.Open(result);

            var old = before.Structure.Catalog.CatalogDictionary.Without("Metadata");
            var catalog = after.Structure.Catalog.CatalogDictionary.Without("Metadata");

            if (after.NumberOfPages != before.NumberOfPages || !catalog.Equals(old) || !info.Equals(Resolve(after, after.Structure.Trailer.Info)) || Original(result)?.Length != original.Length)
            {
                throw new PdfDetailsException("the result didn't read back the same");
            }
        }

        // PdfPig's writer doesn't escape names, which breaks ones such as /CrossMarkDomains#5B1#5D
        private static void WriteToken(IToken token, Stream output)
        {
            void Text(string text) => output.Write(Encoding.ASCII.GetBytes(text));

            switch (token)
            {
                case DictionaryToken dictionary:
                    Text("<<");

                    foreach (var (name, value) in dictionary.Data)
                    {
                        WriteToken(NameToken.Create(name), output);
                        Text(" ");
                        WriteToken(value, output);
                        Text("\n");
                    }

                    Text(">>");
                    break;
                case ArrayToken array:
                    Text("[");

                    foreach (var item in array.Data)
                    {
                        WriteToken(item, output);
                        Text(" ");
                    }

                    Text("]");
                    break;
                case NameToken name:
                    Text("/" + string.Concat(Encoding.Latin1.GetBytes(name.Data).Select(b => b is > 32 and < 127 && !"#()<>[]{}/%".Contains((char)b) ? ((char)b).ToString() : $"#{b:X2}")));
                    break;
                default:
                    new TokenWriter().WriteToken(token, output);
                    break;
            }
        }

        private static IToken Resolve(PdfDocument document, IToken token)
        {
            return token is IndirectReferenceToken reference ? document.Structure.GetObject(reference.Data)?.Data : token;
        }

        private static string Read(PdfDocument document, DictionaryToken info, string name)
        {
            return info.TryGet(NameToken.Create(name), out var token) ? Text(Resolve(document, token))?.Trim('\0', ' ') : null;
        }

        private static string Text(IToken token)
        {
            return token switch
            {
                StringToken text => text.Data,
                HexToken hex when hex.Bytes.Length > 1 && hex.Bytes[0] == 0xFE && hex.Bytes[1] == 0xFF => Encoding.BigEndianUnicode.GetString(hex.Bytes.ToArray(), 2, hex.Bytes.Length - 2),
                HexToken hex => hex.Data,
                _ => null
            };
        }

        private static long StartXref(byte[] file)
        {
            var tail = Encoding.ASCII.GetString(file, Math.Max(0, file.Length - 2048), Math.Min(2048, file.Length));
            var match = Regex.Match(tail, @"startxref\s+(\d{1,10})\s", RegexOptions.RightToLeft);

            return match.Success ? long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : -1;
        }

        private static bool Starts(byte[] file, long at, string text)
        {
            return file.AsSpan((int)at).StartsWith(Encoding.ASCII.GetBytes(text));
        }
    }
}
