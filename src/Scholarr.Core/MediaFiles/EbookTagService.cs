using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using NLog;
using PdfSharpCore.Pdf.IO;
using Scholarr.Common.Serializer;
using Scholarr.Core.MediaFiles.Azw;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;
using VersOne.Epub;
using VersOne.Epub.Schema;
using PdfPigDocument = UglyToad.PdfPig.PdfDocument;

namespace Scholarr.Core.MediaFiles
{
    public interface IEBookTagService
    {
        ParsedTrackInfo ReadTags(IFileInfo file);
    }

    public class EBookTagService : IEBookTagService
    {
        private readonly Logger _logger;

        public EBookTagService(Logger logger)
        {
            _logger = logger;
        }

        public ParsedTrackInfo ReadTags(IFileInfo file)
        {
            var extension = file.Extension.ToLower();
            _logger.Trace($"Got extension '{extension}'");

            switch (extension)
            {
                case ".pdf":
                    return ReadPdf(file.FullName);
                case ".epub":
                case ".kepub":
                    return ReadEpub(file.FullName);
                case ".azw3":
                case ".mobi":
                    return ReadAzw3(file.FullName);
                default:
                    return Parser.Parser.ParseTitle(file.FullName);
            }
        }

        private ParsedTrackInfo ReadEpub(string file)
        {
            _logger.Trace($"Reading {file}");
            var result = new ParsedTrackInfo
            {
                Quality = new QualityModel
                {
                    Quality = Quality.EPUB,
                    QualityDetectionSource = QualityDetectionSource.TagLib
                }
            };

            try
            {
                using (var workRef = EpubReader.OpenWork(file))
                {
                    result.Authors = workRef.ResearcherList;
                    result.WorkTitle = workRef.Title;

                    var meta = workRef.Schema.Package.Metadata;

                    _logger.Trace(meta.ToJson());

                    result.Isbn = GetIsbn(meta?.Identifiers);
                    result.Asin = meta?.Identifiers?.FirstOrDefault(x => x.Scheme?.ToLower().Contains("asin") ?? false)?.Identifier;
                    result.Doi = meta?.Identifiers?.FirstOrDefault(x => x.Scheme?.ToLower() == "doi")?.Identifier;
                    result.OpenAlexId = meta?.Identifiers?.FirstOrDefault(x => x.Scheme?.ToLower() == "openalex")?.Identifier;
                    result.Language = meta?.Languages?.FirstOrDefault();
                    result.Publisher = meta?.Publishers?.FirstOrDefault();
                    result.Disambiguation = meta?.Description;

                    result.CollectionTitle = meta?.MetaItems?.FirstOrDefault(x => x.Name == "calibre:series")?.Content;
                    result.CollectionIndex = meta?.MetaItems?.FirstOrDefault(x => x.Name == "calibre:series_index")?.Content;
                }
            }
            catch (Exception e)
            {
                _logger.Error(e, "Error reading epub");
                result.Quality.QualityDetectionSource = QualityDetectionSource.Extension;
            }

            _logger.Trace($"Got:\n{result.ToJson()}");

            return result;
        }

        private ParsedTrackInfo ReadAzw3(string file)
        {
            _logger.Trace($"Reading {file}");
            var result = new ParsedTrackInfo();

            try
            {
                var work = new Azw3File(file);
                result.Authors = work.Researchers;
                result.WorkTitle = work.Title;
                result.Isbn = StripIsbn(work.Isbn);
                result.Asin = work.Asin;
                result.Language = work.Language;
                result.Disambiguation = work.Description;
                result.Publisher = work.Publisher;
                result.Label = work.Imprint;
                result.Source = work.Source;

                result.Quality = new QualityModel
                {
                    Quality = work.Version <= 6 ? Quality.MOBI : Quality.AZW3,
                    QualityDetectionSource = QualityDetectionSource.TagLib
                };
            }
            catch (Exception e)
            {
                _logger.Error(e, "Error reading file");

                result.Quality = new QualityModel
                {
                    Quality = Path.GetExtension(file) == ".mobi" ? Quality.MOBI : Quality.AZW3,
                    QualityDetectionSource = QualityDetectionSource.Extension
                };
            }

            _logger.Trace($"Got {result.ToJson()}");

            return result;
        }

        private ParsedTrackInfo ReadPdf(string file)
        {
            _logger.Trace($"Reading {file}");
            var result = new ParsedTrackInfo
            {
                Quality = new QualityModel
                {
                    Quality = Quality.PDF,
                    QualityDetectionSource = QualityDetectionSource.TagLib
                }
            };

            // Which version the PDF is, when its name says (#52)
            QualityParser.ParsePdfVersion(Path.GetFileNameWithoutExtension(file), result.Quality);

            try
            {
                var work = PdfReader.Open(file, PdfDocumentOpenMode.InformationOnly);
                if (work.Info != null)
                {
                    result.Authors = new List<string> { work.Info.Author };
                    result.WorkTitle = work.Info.Title;

                    _logger.Trace(work.Info.ToJson());
                }
            }
            catch (Exception e)
            {
                // PdfSharpCore can't read some valid PDFs, such as LaTeX output that keeps a stream's
                // length in an object stream (#73, #74). PdfPig can.
                _logger.Debug(e, "PdfSharpCore couldn't read {0}, trying PdfPig", file);
                ReadPdfWithPdfPig(file, result);
            }

            _logger.Trace($"Got:\n{result.ToJson()}");

            return result;
        }

        private void ReadPdfWithPdfPig(string file, ParsedTrackInfo result)
        {
            try
            {
                using var document = PdfPigDocument.Open(file);
                var info = document.Information;

                result.Authors = new List<string> { info.Author };
                result.WorkTitle = info.Title;
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't read the title and author from {0}", file);
                result.Quality.QualityDetectionSource = QualityDetectionSource.Extension;
            }
        }

        public string GetIsbn(IEnumerable<EpubMetadataIdentifier> ids)
        {
            var candidates = ids.Select(x => StripIsbn(x?.Identifier))
                .Where(x => x != null)
                .OrderByDescending(x => x.Length);

            return candidates.FirstOrDefault(x => x.StartsWith("978"))
                ?? candidates.FirstOrDefault(x => x.StartsWith("979"))
                ?? candidates.FirstOrDefault();
        }

        private string GetIsbnChars(string input)
        {
            if (input == null)
            {
                return null;
            }

            return new string(input.Where(c => char.IsDigit(c) || c == 'X' || c == 'x').ToArray());
        }

        private string StripIsbn(string input)
        {
            var isbn = GetIsbnChars(input);

            if (isbn == null)
            {
                return null;
            }
            else if ((isbn.Length == 10 && ValidateIsbn10(isbn)) ||
                (isbn.Length == 13 && ValidateIsbn13(isbn)))
            {
                return isbn;
            }

            return null;
        }

        private static char Isbn10Checksum(string isbn)
        {
            var sum = 0;
            for (var i = 0; i < 9; i++)
            {
                sum += int.Parse(isbn[i].ToString()) * (10 - i);
            }

            var result = sum % 11;

            if (result == 0)
            {
                return '0';
            }
            else if (result == 1)
            {
                return 'X';
            }

            return (11 - result).ToString()[0];
        }

        private static char Isbn13Checksum(string isbn)
        {
            var result = 0;
            for (var i = 0; i < 12; i++)
            {
                result += int.Parse(isbn[i].ToString()) * ((i % 2 == 0) ? 1 : 3);
            }

            result %= 10;

            return result == 0 ? '0' : (10 - result).ToString()[0];
        }

        private static bool ValidateIsbn10(string isbn)
        {
            return ulong.TryParse(isbn.Substring(0, 9), out _) && isbn[9] == Isbn10Checksum(isbn);
        }

        private static bool ValidateIsbn13(string isbn)
        {
            return ulong.TryParse(isbn, out _) && isbn[12] == Isbn13Checksum(isbn);
        }
    }
}
