using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>
    /// Display helpers for the manufacturer parts catalog (same rules as the web Parts Catalog screen):
    /// tidy ALL-CAPS catalog names, readable production dates, "replaced by" numbers and brand monograms.
    /// </summary>
    public static class PartsCatalogText
    {
        private const int ShortNoteLength = 28;

        // Abbreviations that stay upper-case when an ALL-CAPS catalog name is tidied.
        private static readonly HashSet<string> KeepUpper = new(StringComparer.Ordinal)
        {
            "ABS", "A/C", "AC", "ECU", "LED", "USB", "GPS", "DSC", "DXC", "CD", "DVD", "TV", "LH", "RH", "OBD", "SRS",
            "EGR", "ESP", "ASR", "CVT", "AWD", "4WD", "2WD", "RDC", "PDC", "TPMS", "HVAC", "EPS", "MAF", "PCV", "VIN", "DX", "EX", "LX"
        };

        private static readonly Regex TokenPattern = new("[A-Z0-9/]+", RegexOptions.Compiled);
        private static readonly Regex LongWordPattern = new("[A-Z]{4,}", RegexOptions.Compiled);
        private static readonly Regex DateRangePattern = new("^([^-]*)-([^-]*)$", RegexOptions.Compiled);
        private static readonly Regex ReplacedByPattern = new(@"Replaced by\s+([A-Z]?\s?\d[\d ]{4,}\d)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static string Count(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>Sentence-cases an ALL-CAPS catalog name; mixed-case text and short codes are returned unchanged.</summary>
        public static string TidyName(string? value)
        {
            var text = (value ?? string.Empty).Trim();
            if (text.Length == 0 || !string.Equals(text, text.ToUpperInvariant(), StringComparison.Ordinal) || !LongWordPattern.IsMatch(text))
            {
                return text;
            }

            var first = true;
            return TokenPattern.Replace(text, match =>
            {
                var token = match.Value;
                var keep = KeepUpper.Contains(token);
                foreach (var character in token)
                {
                    if (char.IsDigit(character))
                    {
                        keep = true;
                        break;
                    }
                }

                if (keep)
                {
                    first = false;
                    return token;
                }

                var lower = token.ToLowerInvariant();
                var result = first ? char.ToUpperInvariant(lower[0]) + lower.Substring(1) : lower;
                first = false;
                return result;
            });
        }

        /// <summary>Catalog production dates arrive as "from-to" with either side optional ("09/2009-", "-03/2010").</summary>
        public static string BuiltText(string? value)
        {
            var text = (value ?? string.Empty).Trim();
            if (text.Length == 0 || text == "-")
            {
                return string.Empty;
            }

            var match = DateRangePattern.Match(text);
            if (!match.Success)
            {
                return text;
            }

            var from = match.Groups[1].Value.Trim();
            var to = match.Groups[2].Value.Trim();
            if (from.Length > 0 && to.Length > 0) return $"{from} – {to}";
            if (from.Length > 0) return $"from {from}";
            if (to.Length > 0) return $"until {to}";
            return string.Empty;
        }

        public static string ReplacedBy(string? comment)
        {
            var match = ReplacedByPattern.Match(comment ?? string.Empty);
            return match.Success ? match.Groups[1].Value.Replace(" ", string.Empty) : string.Empty;
        }

        public static string ShortNote(string? comment)
        {
            var text = (comment ?? string.Empty).Trim();
            return text.Length > 0 && text.Length <= ShortNoteLength && text.IndexOf("replaced by", StringComparison.OrdinalIgnoreCase) < 0
                ? text
                : string.Empty;
        }

        /// <summary>Two-letter brand monogram: "Mercedes-Benz" → MB, "BMW" → BM.</summary>
        public static string BrandMark(string? brand)
        {
            var parts = (brand ?? string.Empty).Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "··";
            var mark = parts.Length > 1
                ? string.Concat(parts[0][0], parts[1][0])
                : parts[0].Substring(0, Math.Min(2, parts[0].Length));
            return mark.ToUpperInvariant();
        }

        public static string ShortBrand(string? brand)
        {
            var text = brand ?? string.Empty;
            var dash = text.IndexOf('-');
            return dash > 0 ? text.Substring(0, dash) : text;
        }

        public static string CarName(string? brand, string? model, int usedCarId, bool shortBrand)
        {
            var name = $"{(shortBrand ? ShortBrand(brand) : brand)} {model}".Trim();
            return name.Length > 0 ? name : $"Car {usedCarId.ToString(CultureInfo.InvariantCulture)}";
        }
    }
}
