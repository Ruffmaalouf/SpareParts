using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// Shows a manufacturer catalog diagram from its https address. Catalog diagrams are black line
    /// art on white; with <see cref="Invert"/> on (the default) they are redrawn as light lines on a
    /// transparent background so they sit on the dark Ignition surface like the web Parts Catalog.
    /// Pictures are downloaded once per address and shared between the thumbnail and the large view.
    /// </summary>
    public sealed class CatalogDiagramImage : Image
    {
        private const int MaxCachedPictures = 240;

        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
        private static readonly ConcurrentDictionary<string, Task<BitmapSource?>> Cache = new(StringComparer.Ordinal);

        public static readonly DependencyProperty SourceUrlProperty = DependencyProperty.Register(
            nameof(SourceUrl), typeof(string), typeof(CatalogDiagramImage), new PropertyMetadata(null, OnPictureChanged));

        public static readonly DependencyProperty InvertProperty = DependencyProperty.Register(
            nameof(Invert), typeof(bool), typeof(CatalogDiagramImage), new PropertyMetadata(true, OnPictureChanged));

        public string? SourceUrl
        {
            get => (string?)GetValue(SourceUrlProperty);
            set => SetValue(SourceUrlProperty, value);
        }

        public bool Invert
        {
            get => (bool)GetValue(InvertProperty);
            set => SetValue(InvertProperty, value);
        }

        private static void OnPictureChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            ((CatalogDiagramImage)sender).LoadPicture();
        }

        private async void LoadPicture()
        {
            var url = SourceUrl;
            var invert = Invert;
            Source = null;

            // Only real https addresses are loaded; anything else stays blank.
            if (string.IsNullOrWhiteSpace(url)
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps)
            {
                return;
            }

            try
            {
                if (Cache.Count > MaxCachedPictures) Cache.Clear();
                var key = (invert ? "i|" : "n|") + url;
                var picture = await Cache.GetOrAdd(key, _ => DownloadAsync(uri, invert));
                if (picture == null) Cache.TryRemove(key, out _);

                // The bound address may have changed while this one was downloading.
                if (string.Equals(SourceUrl, url, StringComparison.Ordinal) && Invert == invert)
                {
                    Source = picture;
                }
            }
            catch (Exception)
            {
                // A missing or unreachable picture leaves the frame empty; the part list still works.
                Source = null;
            }
        }

        private static async Task<BitmapSource?> DownloadAsync(Uri uri, bool invert)
        {
            try
            {
                var bytes = await Http.GetByteArrayAsync(uri).ConfigureAwait(false);
                return await Task.Run(() => Decode(bytes, invert)).ConfigureAwait(false);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static BitmapSource Decode(byte[] bytes, bool invert)
        {
            using var stream = new MemoryStream(bytes);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapSource frame = decoder.Frames[0];
            if (!invert)
            {
                frame.Freeze();
                return frame;
            }

            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            var width = converted.PixelWidth;
            var height = converted.PixelHeight;
            var stride = width * 4;
            var pixels = new byte[stride * height];
            converted.CopyPixels(pixels, stride, 0);

            // Dark ink becomes opaque near-white, white paper becomes transparent (a "screen" blend).
            for (var offset = 0; offset < pixels.Length; offset += 4)
            {
                var luminance = (pixels[offset] * 29 + pixels[offset + 1] * 150 + pixels[offset + 2] * 77) >> 8;
                var ink = (255 - luminance) * pixels[offset + 3] / 255;
                var alpha = Math.Min(255, ink * 118 / 100);
                pixels[offset] = 244;
                pixels[offset + 1] = 244;
                pixels[offset + 2] = 245;
                pixels[offset + 3] = (byte)alpha;
            }

            var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            result.Freeze();
            return result;
        }
    }
}
