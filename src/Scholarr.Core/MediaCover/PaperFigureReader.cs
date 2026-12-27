using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.Disk;
using SkiaSharp;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Scholarr.Core.MediaCover
{
    public interface IPaperFigureReader
    {
        // A good picture in a PDF as a JPEG, counted from 1; null when it has none or can't be read
        byte[] Read(string path, int number = 1);

        // All of them, in the same order
        List<byte[]> ReadAll(string path);
    }

    // Finds pictures for a paper's card in its PDF (#121). The PDF comes from outside, so its size,
    // the size of its pictures and the time are limited, and nothing it does is an error.
    // Charts drawn as lines are not stored as pictures and are not found.
    public class PaperFigureReader : IPaperFigureReader
    {
        public const long MaxFileSize = 100 * 1024 * 1024;
        public const long MaxPixels = 40_000_000;

        private const int MaxPages = 30;
        private const int MaxFigures = 24;
        private const int MaxOutputSize = 600;
        private const int JpegQuality = 90;

        private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public PaperFigureReader(IDiskProvider diskProvider, Logger logger)
        {
            _diskProvider = diskProvider;
            _logger = logger;
        }

        // Tiny pictures are logos and icons, long thin ones are rules and banners, and one that fills
        // the page is a scan of it. share is the part of the page the picture covers.
        public static bool IsGood(int width, int height, double share, double ratio)
        {
            return width >= 250 && height >= 150 &&
                   (long)width * height <= MaxPixels &&
                   share >= 0.06 && share <= 0.85 &&
                   ratio >= 0.4 && ratio <= 3.5;
        }

        public byte[] Read(string path, int number = 1)
        {
            return Figures(path, number).ElementAtOrDefault(number - 1);
        }

        public List<byte[]> ReadAll(string path)
        {
            return Figures(path, MaxFigures);
        }

        private List<byte[]> Figures(string path, int count)
        {
            try
            {
                if (_diskProvider.GetFileSize(path) > MaxFileSize)
                {
                    _logger.Debug("{0} is too large to look for figures", path);
                    return new List<byte[]>();
                }

                using var cancel = new CancellationTokenSource(TimeLimit);
                var token = cancel.Token;
                var read = Task.Run(() => Figures(path, token).Take(count).ToList());

                // The token stops the reading between pictures; this also covers one that hangs
                if (!read.Wait(TimeLimit + TimeSpan.FromSeconds(5)))
                {
                    _logger.Debug("Looking for figures in {0} took too long", path);
                    return new List<byte[]>();
                }

                return read.Result;
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Couldn't look for figures in {0}", path);
                return new List<byte[]>();
            }
        }

        private static IEnumerable<byte[]> Figures(string path, CancellationToken token)
        {
            using var document = PdfDocument.Open(path);

            // A picture that is on several pages counts once
            var seen = new HashSet<string>();

            for (var number = 1; number <= Math.Min(document.NumberOfPages, MaxPages); number++)
            {
                if (token.IsCancellationRequested)
                {
                    yield break;
                }

                var page = document.GetPage(number);

                var pictures = page.GetImages()
                    .Where(i => !i.IsImageMask)
                    .Select(i => (Image: i, Share: Share(i, page)))
                    .Where(i => IsGood(i.Image.WidthInSamples, i.Image.HeightInSamples, i.Share, Ratio(i.Image)))
                    .OrderByDescending(i => Math.Round(i.Share, 2))
                    .ThenByDescending(i => (long)i.Image.WidthInSamples * i.Image.HeightInSamples)
                    .Select(i => i.Image)
                    .ToList();

                // Some PDFs hold a picture twice, one copy on top of the other
                pictures = pictures.Where((image, i) => !pictures.Take(i).Any(earlier => Overlap(earlier, image) > 0.7)).ToList();

                foreach (var image in pictures)
                {
                    if (token.IsCancellationRequested)
                    {
                        yield break;
                    }

                    var jpeg = ToJpeg(image);

                    if (jpeg != null && seen.Add(Convert.ToBase64String(SHA256.HashData(jpeg))))
                    {
                        yield return jpeg;
                    }
                }
            }
        }

        // The part of the smaller picture that the other one covers
        private static double Overlap(IPdfImage first, IPdfImage second)
        {
            var a = first.BoundingBox;
            var b = second.BoundingBox;
            var width = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
            var height = Math.Min(a.Top, b.Top) - Math.Max(a.Bottom, b.Bottom);

            return width <= 0 || height <= 0 ? 0 : width * height / Math.Min(a.Width * a.Height, b.Width * b.Height);
        }

        private static double Share(IPdfImage image, Page page)
        {
            return Math.Abs(image.BoundingBox.Width * image.BoundingBox.Height) / (page.Width * page.Height);
        }

        private static double Ratio(IPdfImage image)
        {
            return image.BoundingBox.Height == 0 ? 0 : Math.Abs(image.BoundingBox.Width / image.BoundingBox.Height);
        }

        private static byte[] ToJpeg(IPdfImage image)
        {
            // JPEG pictures are stored as they are; PdfPig converts most others
            using var original = image.TryGetPng(out var png) ? Decode(png) : Decode(image.RawBytes.ToArray());

            if (original == null)
            {
                return null;
            }

            var scale = Math.Min(1, (double)MaxOutputSize / Math.Max(original.Width, original.Height));
            var size = new SKImageInfo(Math.Max(1, (int)(original.Width * scale)), Math.Max(1, (int)(original.Height * scale)));

            // JPEG has no transparency, which would turn black
            using var surface = SKSurface.Create(size);
            using var picture = SKImage.FromBitmap(original);
            surface.Canvas.Clear(SKColors.White);
            surface.Canvas.DrawImage(picture, size.Rect, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

            using var snapshot = surface.Snapshot();
            using var data = snapshot.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);

            return data.ToArray();
        }

        private static SKBitmap Decode(byte[] bytes)
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);

            // The picture itself can claim another size than the PDF does
            return codec == null || (long)codec.Info.Width * codec.Info.Height > MaxPixels ? null : SKBitmap.Decode(codec);
        }
    }
}
