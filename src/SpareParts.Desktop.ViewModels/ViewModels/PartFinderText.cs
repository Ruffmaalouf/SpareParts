using System;
using System.Globalization;
using System.Linq;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Small display helpers shared by the part search and the sale being made.</summary>
    public static class PartFinderText
    {
        public static string Count(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

        public static string Amount(decimal value)
            => value.ToString(decimal.Truncate(value) == value ? "#,0" : "#,0.00", CultureInfo.InvariantCulture);

        /// <summary>An amount the way it is typed: no thousands separators.</summary>
        public static string Input(decimal value) => value.ToString(decimal.Truncate(value) == value ? "0" : "0.00", CultureInfo.InvariantCulture);

        public static string CurrencyMark(string? currency)
        {
            var code = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
            return code == "USD" ? "$" : code;
        }

        /// <summary>Reads a typed amount. "12,50" is 12.50 (some keyboards only offer a comma), while "1,250" is still 1250.</summary>
        public static bool TryReadAmount(string? text, out decimal value)
        {
            var typed = (text ?? string.Empty).Trim();
            var comma = typed.IndexOf(',');
            var isDecimalComma = comma > 0
                && typed.Length - comma - 1 is 1 or 2
                && typed.Count(character => !char.IsAsciiDigit(character)) == 1;

            return decimal.TryParse(
                typed.Replace(",", isDecimalComma ? "." : string.Empty, StringComparison.Ordinal),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out value);
        }

        /// <summary>A part number, code or barcode without spaces, dashes and dots, ready to compare.</summary>
        public static string Compact(string? value)
            => new((value ?? string.Empty).Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
    }
}
