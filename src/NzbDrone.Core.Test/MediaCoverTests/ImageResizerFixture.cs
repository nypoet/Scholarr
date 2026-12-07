using System;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Test.Framework;
using SkiaSharp;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class ImageResizerFixture : CoreTest<ImageResizer>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(It.IsAny<string>()))
                  .Returns<string>(s => File.Exists(s));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.DeleteFile(It.IsAny<string>()))
                  .Callback<string>(s => File.Delete(s));
        }

        private string GivenImage(string name, int width, int height, SKEncodedImageFormat format)
        {
            var path = Path.Combine(TempFolder, name);

            using var bitmap = new SKBitmap(width, height);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.SteelBlue);
            }

            using var data = bitmap.Encode(format, 90);
            using var stream = File.Create(path);
            data.SaveTo(stream);

            return path;
        }

        private static SKCodec Open(string path)
        {
            var codec = SKCodec.Create(path);
            codec.Should().NotBeNull();
            return codec;
        }

        [Test]
        public void should_resize_image()
        {
            var mainFile = Path.Combine(TempFolder, "logo.png");
            var resizedFile = Path.Combine(TempFolder, "logo-170.png");

            File.Copy(GetTestPath("Files/1024.png"), mainFile);

            Subject.Resize(mainFile, resizedFile, 170);

            var fileInfo = new FileInfo(resizedFile);
            fileInfo.Exists.Should().BeTrue();
            fileInfo.Length.Should().BeInRange(1000, 30000);

            using var codec = Open(resizedFile);
            codec.Info.Height.Should().Be(170);
            codec.Info.Width.Should().Be(170);
            codec.EncodedFormat.Should().Be(SKEncodedImageFormat.Png);
        }

        [Test]
        public void should_keep_aspect_ratio_and_write_jpeg_for_jpg_destination()
        {
            var mainFile = GivenImage("cover.jpg", 600, 900, SKEncodedImageFormat.Jpeg);
            var resizedFile = Path.Combine(TempFolder, "cover-250.jpg");

            Subject.Resize(mainFile, resizedFile, 250);

            using var codec = Open(resizedFile);
            codec.Info.Height.Should().Be(250);
            codec.Info.Width.Should().Be(167);
            codec.EncodedFormat.Should().Be(SKEncodedImageFormat.Jpeg);
        }

        [Test]
        public void should_delete_file_if_failed()
        {
            var mainFile = Path.Combine(TempFolder, "junk.png");
            var resizedFile = Path.Combine(TempFolder, "junk-170.png");

            File.WriteAllText(mainFile, "Just some junk data that should make it throw an Exception.");
            File.WriteAllText(resizedFile, "Left over from an earlier attempt");

            Assert.Throws(Is.InstanceOf<Exception>(), () => Subject.Resize(mainFile, resizedFile, 170));

            File.Exists(resizedFile).Should().BeFalse();
        }

        [Test]
        public void should_refuse_images_larger_than_the_limit()
        {
            var mainFile = GivenImage("huge.png", ImageResizer.MaxDimension + 1, 1, SKEncodedImageFormat.Png);
            var resizedFile = Path.Combine(TempFolder, "huge-250.png");

            Assert.Throws<InvalidDataException>(() => Subject.Resize(mainFile, resizedFile, 250));

            File.Exists(resizedFile).Should().BeFalse();
        }
    }
}
