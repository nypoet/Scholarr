using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text;
using NLog;
using NzbDrone.Core.Configuration;
using PdfSharpCore.Pdf.IO;
using UglyToad.PdfPig.Exceptions;
using PdfPigDocument = UglyToad.PdfPig.PdfDocument;

namespace NzbDrone.Core.MediaFiles.BookImport
{
    public interface IImportFileValidator
    {
        // Why the file can't be imported, or null when it can
        string Check(IFileInfo file);
    }

    // Checks a file before import reads anything from it (#65): its first bytes must match its
    // extension, it must be under the size cap, and a PDF must open (in PdfSharpCore or, failing that,
    // PdfPig). Files are only read, never run.
    public class ImportFileValidator : IImportFileValidator
    {
        private const int HeaderLength = 4096;

        private static readonly Dictionary<string, Func<byte[], bool>> Signatures = new (StringComparer.OrdinalIgnoreCase)
        {
            // A PDF header may follow up to 1 KB of junk (PDF 1.7, Annex H)
            { ".pdf", h => IndexOf(h, "%PDF-", 1024) >= 0 },

            // A ZIP whose first entry, "mimetype", says EPUB
            { ".epub", IsEpub },
            { ".kepub", IsEpub },

            // A Palm database of type BOOK, creator MOBI
            { ".mobi", h => At(h, 60, "BOOKMOBI") },
            { ".azw3", h => At(h, 60, "BOOKMOBI") },

            // MPEG-4 audio: an ftyp box
            { ".m4b", h => At(h, 4, "ftyp") },
            { ".m4a", h => At(h, 4, "ftyp") },
            { ".m4p", h => At(h, 4, "ftyp") },
            { ".mp4a", h => At(h, 4, "ftyp") },
            { ".alac", h => At(h, 4, "ftyp") },

            // MPEG audio: an ID3 tag or a frame sync
            { ".mp3", IsMpegAudio },
            { ".mp2", IsMpegAudio },

            // These may start with an ID3 tag too
            { ".flac", h => At(h, 0, "fLaC") || At(h, 0, "ID3") },
            { ".ape", h => At(h, 0, "MAC ") || At(h, 0, "ID3") },
            { ".wavpack", h => At(h, 0, "wvpk") },
            { ".wav", h => At(h, 0, "RIFF") && At(h, 8, "WAVE") },
            { ".ogg", h => At(h, 0, "OggS") },
            { ".oga", h => At(h, 0, "OggS") },
            { ".vorbis", h => At(h, 0, "OggS") },

            // ASF header object
            { ".wma", h => h.Length >= 8 && h.Take(8).SequenceEqual(new byte[] { 0x30, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11 }) },

            // Raw AAC has no fixed signature: only the size cap applies
        };

        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public ImportFileValidator(IConfigService configService, Logger logger)
        {
            _configService = configService;
            _logger = logger;
        }

        public string Check(IFileInfo file)
        {
            var extension = file.Extension;
            var audio = MediaFileExtensions.AudioExtensions.Contains(extension);
            var capMb = audio ? _configService.MaximumAudioSize : _configService.MaximumDocumentSize;

            if (file.Length == 0)
            {
                return "The file is empty";
            }

            if (file.Length > capMb * 1024L * 1024L)
            {
                return $"The file is {file.Length / 1024 / 1024} MB, more than the {capMb} MB limit for {(audio ? "audio" : "documents")}";
            }

            try
            {
                using var stream = file.OpenRead();

                var header = new byte[HeaderLength];
                var read = stream.Read(header, 0, header.Length);
                Array.Resize(ref header, read);

                if (Signatures.TryGetValue(extension, out var matches) && !matches(header))
                {
                    return $"The file isn't a real {extension.TrimStart('.').ToUpperInvariant()} file";
                }

                if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    stream.Position = 0;
                    return CheckPdf(stream);
                }
            }
            catch (IOException ex)
            {
                _logger.Debug(ex, "Couldn't read {0}", file.FullName);
                return "The file can't be read";
            }

            return null;
        }

        private string CheckPdf(Stream stream)
        {
            try
            {
                using var document = PdfReader.Open(stream, PdfDocumentOpenMode.InformationOnly);

                return document.PageCount == 0 ? "The PDF has no pages" : null;
            }
            catch (PdfReaderException ex) when (ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase))
            {
                return "The PDF is locked with a password";
            }
            catch (Exception ex)
            {
                // PdfSharpCore can't read some valid PDFs, such as a stream whose length is kept in an
                // object stream (common in LaTeX output, #73). PdfPig can, so it gets a second look.
                _logger.Debug(ex, "PdfSharpCore couldn't open the PDF, trying PdfPig");
                stream.Position = 0;
                return CheckPdfWithPdfPig(stream);
            }
        }

        private string CheckPdfWithPdfPig(Stream stream)
        {
            try
            {
                using var document = PdfPigDocument.Open(stream);

                return document.NumberOfPages == 0 ? "The PDF has no pages" : null;
            }
            catch (PdfDocumentEncryptedException)
            {
                return "The PDF is locked with a password";
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "PDF didn't open");
                return "The PDF is damaged and can't be opened";
            }
        }

        private static bool IsEpub(byte[] header)
        {
            return At(header, 0, "PK\u0003\u0004") && IndexOf(header, "application/epub+zip", header.Length) >= 0;
        }

        private static bool IsMpegAudio(byte[] header)
        {
            return At(header, 0, "ID3") || (header.Length >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0);
        }

        private static bool At(byte[] header, int offset, string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);

            return header.Length >= offset + bytes.Length && header.Skip(offset).Take(bytes.Length).SequenceEqual(bytes);
        }

        private static int IndexOf(byte[] header, string text, int within)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            var last = Math.Min(within, header.Length - bytes.Length);

            for (var i = 0; i <= last; i++)
            {
                if (header.Skip(i).Take(bytes.Length).SequenceEqual(bytes))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
