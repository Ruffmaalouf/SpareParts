using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SpareParts.Desktop.Wpf.Media
{
    /// <summary>Opens a photo at the size it is shown, turned the way the camera was held.</summary>
    public static class PhotoReader
    {
        private const string JpegOrientation = "/app1/ifd/{ushort=274}";

        /// <summary>The picture can be used on any thread. Throws when Windows cannot open the file.</summary>
        public static BitmapSource Read(byte[] file, int maxSide)
        {
            using var stream = new MemoryStream(file);
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
            var isWide = frame.PixelWidth >= frame.PixelHeight;
            var isTooLarge = Math.Max(frame.PixelWidth, frame.PixelHeight) > maxSide;
            var angle = ReadAngle(frame);

            stream.Position = 0;
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.CacheOption = BitmapCacheOption.OnLoad;
            picture.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            picture.StreamSource = stream;
            if (isTooLarge && isWide)
            {
                picture.DecodePixelWidth = maxSide;
            }
            else if (isTooLarge)
            {
                picture.DecodePixelHeight = maxSide;
            }

            picture.EndInit();
            picture.Freeze();
            if (angle == 0)
            {
                return picture;
            }

            var turned = new TransformedBitmap(picture, new RotateTransform(angle));
            turned.Freeze();
            return turned;
        }

        /// <summary>How far a JPEG must be turned to stand upright: 0, 90, 180 or 270.</summary>
        public static int ReadAngle(BitmapFrame frame)
        {
            try
            {
                return (frame.Metadata as BitmapMetadata)?.GetQuery(JpegOrientation) switch
                {
                    (ushort)3 => 180,
                    (ushort)6 => 90,
                    (ushort)8 => 270,
                    _ => 0
                };
            }
            catch (Exception exception) when (exception is NotSupportedException or ArgumentException or InvalidOperationException or IOException)
            {
                // The picture carries no camera notes.
                return 0;
            }
        }
    }
}
