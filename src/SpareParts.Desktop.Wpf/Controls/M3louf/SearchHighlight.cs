using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Shows a text with the typed search words in another colour.</summary>
    public static class SearchHighlight
    {
        public static readonly DependencyProperty TextProperty = Register("Text", typeof(string), string.Empty);
        public static readonly DependencyProperty QueryProperty = Register("Query", typeof(string), string.Empty);
        public static readonly DependencyProperty BrushProperty = Register("Brush", typeof(Brush), Brushes.OrangeRed);

        public static string GetText(DependencyObject element) => (string)element.GetValue(TextProperty);
        public static void SetText(DependencyObject element, string value) => element.SetValue(TextProperty, value);
        public static string GetQuery(DependencyObject element) => (string)element.GetValue(QueryProperty);
        public static void SetQuery(DependencyObject element, string value) => element.SetValue(QueryProperty, value);
        public static Brush GetBrush(DependencyObject element) => (Brush)element.GetValue(BrushProperty);
        public static void SetBrush(DependencyObject element, Brush value) => element.SetValue(BrushProperty, value);

        private static void OnChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            if (element is not TextBlock block) return;

            var text = GetText(block) ?? string.Empty;
            var words = (GetQuery(block) ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(word => word.Length > 1)
                .Select(Regex.Escape)
                .ToArray();

            block.Inlines.Clear();
            if (words.Length == 0)
            {
                block.Inlines.Add(new Run(text));
                return;
            }

            var pattern = string.Join("|", words);
            var position = 0;
            foreach (Match match in Regex.Matches(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                if (match.Index > position) block.Inlines.Add(new Run(text[position..match.Index]));
                block.Inlines.Add(new Run(match.Value) { Foreground = GetBrush(block) });
                position = match.Index + match.Length;
            }

            if (position < text.Length) block.Inlines.Add(new Run(text[position..]));
        }

        private static DependencyProperty Register(string name, Type type, object defaultValue)
            => DependencyProperty.RegisterAttached(name, type, typeof(SearchHighlight), new PropertyMetadata(defaultValue, OnChanged));
    }
}
