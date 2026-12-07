using System;
using System.IO;
using NzbDrone.Common.Disk;
using SkiaSharp;

namespace NzbDrone.Core.MediaCover
{
    public interface IImageResizer
    {
        void Resize(string source, string destination, int height);
    }

    public class ImageResizer : IImageResizer
    {
        // Cover images come from outside sources: refuse implausibly large ones before decoding them.
        public const int MaxDimension = 10000;

        // Thumbnails don't need super high quality
        private const int JpegQuality = 92;

        private readonly IDiskProvider _diskProvider;

        public ImageResizer(IDiskProvider diskProvider)
        {
            _diskProvider = diskProvider;
        }

        public void Resize(string source, string destination, int height)
        {
            try
            {
                using var codec = SKCodec.Create(source) ?? throw new InvalidDataException($"Not a supported image: {source}");
                var info = codec.Info;

                if (info.Width <= 0 || info.Height <= 0 || info.Width > MaxDimension || info.Height > MaxDimension)
                {
                    throw new InvalidDataException($"Image {source} is {info.Width}x{info.Height}; the limit is {MaxDimension}x{MaxDimension}");
                }

                using var original = SKBitmap.Decode(codec) ?? throw new InvalidDataException($"Could not decode image: {source}");

                var width = Math.Max(1, (int)Math.Round((double)original.Width * height / original.Height));

                using var resized = original.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKCubicResampler.Mitchell))
                                    ?? throw new InvalidDataException($"Could not resize image: {source}");

                using var data = resized.Encode(GetFormat(destination), JpegQuality);
                using var output = File.Create(destination);
                data.SaveTo(output);
            }
            catch
            {
                if (_diskProvider.FileExists(destination))
                {
                    _diskProvider.DeleteFile(destination);
                }

                throw;
            }
        }

        // Like the original resizer, the output format follows the destination's extension
        private static SKEncodedImageFormat GetFormat(string destination)
        {
            return Path.GetExtension(destination).ToLowerInvariant() switch
            {
                ".png" => SKEncodedImageFormat.Png,
                ".webp" => SKEncodedImageFormat.Webp,
                _ => SKEncodedImageFormat.Jpeg
            };
        }
    }
}
