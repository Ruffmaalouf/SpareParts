using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SpareParts.Desktop.Wpf.Media
{
    /// <summary>
    /// A photo ready to go out on WhatsApp, which takes JPEG up to 5 MB. Camera photos are far larger than
    /// a chat needs, so they are made smaller here; that also turns other picture types into JPEG.
    /// </summary>
    public sealed class ChatPhotoFile
    {
        private const int MaxSide = 2048;
        private const int PreviewSide = 640;
        private const int Quality = 88;
        private const int KeepAsIsBytes = 1200 * 1024;

        private ChatPhotoFile(string fileName, byte[] content)
        {
            FileName = fileName;
            Content = content;
            Preview = PhotoReader.Read(content, PreviewSide);
        }

        public string FileName { get; }

        public string MimeType => "image/jpeg";

        public byte[] Content { get; }

        public BitmapSource Preview { get; }

        public static ChatPhotoFile Open(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path) + ".jpg";
            try
            {
                var content = File.ReadAllBytes(path);
                return new ChatPhotoFile(name, CanKeep(content) ? content : ToJpeg(PhotoReader.Read(content, MaxSide)));
            }
            catch (Exception exception) when (exception is NotSupportedException or FileFormatException or ArgumentException or OverflowException)
            {
                throw new InvalidDataException($"\"{Path.GetFileName(path)}\" is not a photo Windows can open.", exception);
            }
        }

        /// <summary>A picture copied from another program.</summary>
        public static ChatPhotoFile FromPicture(BitmapSource picture)
        {
            var side = Math.Max(picture.PixelWidth, picture.PixelHeight);
            var sized = side <= MaxSide ? picture : new TransformedBitmap(picture, new ScaleTransform((double)MaxSide / side, (double)MaxSide / side));
            return new ChatPhotoFile("photo.jpg", ToJpeg(sized));
        }

        private static bool CanKeep(byte[] content)
        {
            if (content.Length is 0 or > KeepAsIsBytes)
            {
                return false;
            }

            using var stream = new MemoryStream(content);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            return decoder is JpegBitmapDecoder && PhotoReader.ReadAngle(decoder.Frames[0]) == 0;
        }

        private static byte[] ToJpeg(BitmapSource picture)
        {
            var encoder = new JpegBitmapEncoder { QualityLevel = Quality };
            encoder.Frames.Add(BitmapFrame.Create(OnWhite(picture)));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            return stream.ToArray();
        }

        // JPEG has no see-through parts; without this they would come out black.
        private static BitmapSource OnWhite(BitmapSource picture)
        {
            var source = new FormatConvertedBitmap(picture, PixelFormats.Pbgra32, null, 0);
            var stride = source.PixelWidth * 4;
            var pixels = new byte[stride * source.PixelHeight];
            source.CopyPixels(pixels, stride, 0);
            for (var index = 0; index < pixels.Length; index += 4)
            {
                var white = (byte)(byte.MaxValue - pixels[index + 3]);
                pixels[index] += white;
                pixels[index + 1] += white;
                pixels[index + 2] += white;
            }

            return BitmapSource.Create(source.PixelWidth, source.PixelHeight, 96, 96, PixelFormats.Bgr32, null, pixels, stride);
        }
    }
}
