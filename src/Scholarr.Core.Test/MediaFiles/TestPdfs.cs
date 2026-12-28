using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Scholarr.Core.Test.MediaFiles
{
    public static class TestPdfs
    {
        // A PDF 1.5 whose page content stream keeps its /Length in an object stream, as LaTeX output
        // often does. PdfSharpCore can't open it (#73); PdfPig can. With a title or author, the
        // information dictionary is kept in the object stream too.
        public static byte[] WithLengthInObjectStream(string title = null, string researcher = null)
        {
            const string content = "BT ET";
            var objects = new List<(int Number, string Text)>
            {
                (1, "<< /Type /Catalog /Pages 2 0 R >>"),
                (2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
                (3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 5 0 R >>"),
                (6, content.Length.ToString())
            };

            var info = title == null && researcher == null ? null : "8 0 R";

            if (info != null)
            {
                objects.Add((8, $"<< /Title ({title}) /Author ({researcher}) >>"));
            }

            var body = new StringBuilder();
            var offsets = new List<string>();

            foreach (var (number, text) in objects)
            {
                offsets.Add($"{number} {body.Length}");
                body.Append(text).Append('\n');
            }

            var header = string.Join(" ", offsets) + "\n";
            var packed = Deflate(Encoding.ASCII.GetBytes(header + body));

            using var pdf = new MemoryStream();
            void Write(string text) => pdf.Write(Encoding.ASCII.GetBytes(text));

            Write("%PDF-1.5\n");
            var objectStream = (int)pdf.Length;
            Write($"4 0 obj\n<< /Type /ObjStm /N {objects.Count} /First {header.Length} /Filter /FlateDecode /Length {packed.Length} >>\nstream\n");
            pdf.Write(packed);
            Write("\nendstream\nendobj\n");

            var contentStream = (int)pdf.Length;
            Write($"5 0 obj\n<< /Length 6 0 R >>\nstream\n{content}\nendstream\nendobj\n");

            // Cross-reference stream: type 0 = free, 1 = at an offset, 2 = inside object stream 4
            var xrefOffset = (int)pdf.Length;
            var rows = new List<(int, int, int)> { (0, 0, 255), (2, 4, 0), (2, 4, 1), (2, 4, 2), (1, objectStream, 0), (1, contentStream, 0), (2, 4, 3), (1, xrefOffset, 0) };

            if (info != null)
            {
                rows.Add((2, 4, 4));
            }

            var xref = Deflate(rows.SelectMany(r => new[] { (byte)r.Item1, (byte)(r.Item2 >> 16), (byte)(r.Item2 >> 8), (byte)r.Item2, (byte)r.Item3 }).ToArray());
            var infoEntry = info == null ? "" : $" /Info {info}";

            Write($"7 0 obj\n<< /Type /XRef /Size {rows.Count} /W [1 3 1] /Root 1 0 R{infoEntry} /Filter /FlateDecode /Length {xref.Length} >>\nstream\n");
            pdf.Write(xref);
            Write($"\nendstream\nendobj\nstartxref\n{xrefOffset}\n%%EOF\n");

            return pdf.ToArray();
        }

        // A PDF 1.4 with a plain table of contents. The objects are numbered from 1; the first is the catalog.
        public static byte[] WithTable(string trailer = "", string catalog = "", params string[] more)
        {
            var objects = new[]
            {
                $"<< /Type /Catalog /Pages 2 0 R {catalog} >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] >>"
            }.Concat(more).ToList();

            var pdf = new StringBuilder("%PDF-1.4\n");
            var table = new StringBuilder($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");

            for (var i = 0; i < objects.Count; i++)
            {
                table.Append($"{pdf.Length:0000000000} 00000 n \n");
                pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            }

            var start = pdf.Length;
            pdf.Append(table).Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R {trailer} >>\nstartxref\n{start}\n%%EOF");

            return Encoding.Latin1.GetBytes(pdf.ToString());
        }

        private static byte[] Deflate(byte[] data)
        {
            using var output = new MemoryStream();

            using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
            {
                zlib.Write(data);
            }

            return output.ToArray();
        }
    }
}
