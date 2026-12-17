using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// One line of text with letter spacing, which WPF's TextBlock cannot do. Used for the titles, labels and button words.
    /// Text that is too wide for its place is made a little smaller first and only then cut off with dots.
    /// </summary>
    public sealed class M3Text : FrameworkElement
    {
        private const double SmallestFit = 0.74;
        private const string Dots = "\u2026";

        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            nameof(Text), typeof(string), typeof(M3Text), Measured(string.Empty));

        public static readonly DependencyProperty TrackingProperty = DependencyProperty.Register(
            nameof(Tracking), typeof(double), typeof(M3Text), Measured(0.1));

        public static readonly DependencyProperty IsUpperProperty = DependencyProperty.Register(
            nameof(IsUpper), typeof(bool), typeof(M3Text), Measured(true));

        public static readonly DependencyProperty IsBrushedProperty = DependencyProperty.Register(
            nameof(IsBrushed), typeof(bool), typeof(M3Text), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
            nameof(TextAlignment), typeof(TextAlignment), typeof(M3Text), new FrameworkPropertyMetadata(TextAlignment.Left, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty SlashesProperty = DependencyProperty.Register(
            nameof(Slashes), typeof(bool), typeof(M3Text), Measured(false));

        public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(M3Text), Inherited(SystemFonts.MessageFontFamily));
        public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(M3Text), Inherited(12d));
        public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(M3Text), Inherited(FontWeights.Normal));
        public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(typeof(M3Text), Inherited(FontStyles.Normal));
        public static readonly DependencyProperty FontStretchProperty = TextElement.FontStretchProperty.AddOwner(typeof(M3Text), Inherited(FontStretches.Normal));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(M3Text), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

        private static readonly Brush BrushedLines = CreateBrushedLines();
        private static readonly Brush[] SlashBrushes = { SlashBrush("#FF5A5A60", "#FF1A1A1C"), SlashBrush("#FFFF4A33", "#FFA8120A"), SlashBrush("#FFFFD23A", "#FFCF9200") };

        public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }

        /// <summary>Space between letters, as a part of the font size (0.1 is a tenth).</summary>
        public double Tracking { get => (double)GetValue(TrackingProperty); set => SetValue(TrackingProperty, value); }

        public bool IsUpper { get => (bool)GetValue(IsUpperProperty); set => SetValue(IsUpperProperty, value); }

        /// <summary>Fine lines over the letters, like brushed metal.</summary>
        public bool IsBrushed { get => (bool)GetValue(IsBrushedProperty); set => SetValue(IsBrushedProperty, value); }

        public TextAlignment TextAlignment { get => (TextAlignment)GetValue(TextAlignmentProperty); set => SetValue(TextAlignmentProperty, value); }

        /// <summary>The three slashes of the logo (steel, red, gold) in front of the words.</summary>
        public bool Slashes { get => (bool)GetValue(SlashesProperty); set => SetValue(SlashesProperty, value); }

        public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }

        public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

        public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty); set => SetValue(FontWeightProperty, value); }

        public FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty); set => SetValue(FontStyleProperty, value); }

        public FontStretch FontStretch { get => (FontStretch)GetValue(FontStretchProperty); set => SetValue(FontStretchProperty, value); }

        public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        private double SlashRoom => Slashes ? FontSize * 1.95 : 0;

        private string Shown => IsUpper ? (Text ?? string.Empty).ToUpper(CultureInfo.CurrentCulture) : Text ?? string.Empty;

        protected override AutomationPeer OnCreateAutomationPeer() => new M3TextAutomationPeer(this);

        protected override Size MeasureOverride(Size availableSize)
        {
            var text = Shown;
            if (text.Length == 0)
            {
                return new Size(0, 0);
            }

            var (width, height) = Extent(text, FontSize);
            return new Size(Math.Min(width + SlashRoom, availableSize.Width), height);
        }

        protected override void OnRender(DrawingContext dc)
        {
            var text = Shown;
            if (text.Length == 0 || ActualWidth <= 0)
            {
                return;
            }

            if (Slashes)
            {
                DrawSlashes(dc);
            }

            var size = FontSize;
            var room = Math.Max(0, ActualWidth - SlashRoom);
            var (width, height) = Extent(text, size);
            if (width > room + 0.5)
            {
                size *= Math.Max(SmallestFit, room / width);
                text = Shorten(text, size, room);
                (width, height) = Extent(text, size);
            }

            var left = TextAlignment switch
            {
                TextAlignment.Center => SlashRoom + ((room - width) / 2),
                TextAlignment.Right => SlashRoom + room - width,
                _ => SlashRoom
            };
            var top = (ActualHeight - height) / 2;
            var face = FaceFor(text);
            if (face == null)
            {
                dc.DrawText(Plain(text, size), new Point(left, top));
                return;
            }

            var glyphs = text.Select(letter => face.CharacterToGlyphMap[letter]).ToArray();
            var advances = Advances(face, glyphs, size);
            var origin = new Point(left, top + (face.Baseline * size));
            var run = new GlyphRun(face, 0, false, size, (float)VisualTreeHelper.GetDpi(this).PixelsPerDip, glyphs, origin, advances, null, null, null, null, null, null);
            dc.DrawGlyphRun(Foreground, run);
            if (IsBrushed)
            {
                dc.DrawGlyphRun(BrushedLines, run);
            }
        }

        private void DrawSlashes(DrawingContext dc)
        {
            var height = FontSize * 0.8;
            var top = (ActualHeight - height) / 2;
            var lean = height * 0.4;
            for (var index = 0; index < SlashBrushes.Length; index++)
            {
                var left = index * FontSize * 0.42;
                var bar = FontSize * 0.29;
                var slash = new StreamGeometry();
                using (var context = slash.Open())
                {
                    context.BeginFigure(new Point(left + lean, top), isFilled: true, isClosed: true);
                    context.LineTo(new Point(left + lean + bar, top), isStroked: false, isSmoothJoin: false);
                    context.LineTo(new Point(left + bar, top + height), isStroked: false, isSmoothJoin: false);
                    context.LineTo(new Point(left, top + height), isStroked: false, isSmoothJoin: false);
                }

                dc.DrawGeometry(SlashBrushes[index], null, slash);
            }
        }

        private static Brush SlashBrush(string top, string bottom)
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top), (Color)ColorConverter.ConvertFromString(bottom), 90);
            brush.Freeze();
            return brush;
        }

        private static FrameworkPropertyMetadata Measured(object defaultValue)
            => new(defaultValue, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender);

        private static FrameworkPropertyMetadata Inherited(object defaultValue)
            => new(defaultValue, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits);

        private static Brush CreateBrushedLines()
        {
            var lines = new DrawingGroup();
            lines.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(26, 0, 0, 0)), null, new RectangleGeometry(new Rect(0, 1.1, 8, 0.5))));
            lines.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)), null, new RectangleGeometry(new Rect(0, 1.6, 8, 0.5))));
            var brush = new DrawingBrush(lines)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 8, 2.1),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, 8, 2.1),
                ViewboxUnits = BrushMappingMode.Absolute
            };
            brush.Freeze();
            return brush;
        }

        private string Shorten(string text, double size, double room)
        {
            if (Extent(text, size).Width <= room + 0.5)
            {
                return text;
            }

            for (var length = text.Length - 1; length > 0; length--)
            {
                var candidate = text[..length].TrimEnd() + Dots;
                if (Extent(candidate, size).Width <= room)
                {
                    return candidate;
                }
            }

            return Dots;
        }

        private (double Width, double Height) Extent(string text, double size)
        {
            var face = FaceFor(text);
            if (face == null)
            {
                var plain = Plain(text, size);
                return (plain.WidthIncludingTrailingWhitespace, plain.Height);
            }

            var glyphs = text.Select(letter => face.CharacterToGlyphMap[letter]).ToArray();
            // The space after the last letter is not part of the word, and an italic letter leans a little past its own width.
            var lean = FontStyle == FontStyles.Normal ? 0 : size * 0.06;
            return (Advances(face, glyphs, size).Sum() - (Tracking * size) + lean, face.Height * size);
        }

        private double[] Advances(GlyphTypeface face, IReadOnlyList<ushort> glyphs, double size)
            => glyphs.Select(glyph => (face.AdvanceWidths[glyph] + Tracking) * size).ToArray();

        /// <summary>The font when it has every letter of the text; nothing for Arabic and other scripts, which WPF then draws the normal way.</summary>
        private GlyphTypeface? FaceFor(string text)
        {
            var typeface = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
            return typeface.TryGetGlyphTypeface(out var face) && text.All(letter => face.CharacterToGlyphMap.ContainsKey(letter)) ? face : null;
        }

        private FormattedText Plain(string text, double size)
            => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), size, Foreground, VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }
}
