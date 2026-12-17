using System;
using System.Globalization;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>An amount split into its currency mark and digits, the way the big numbers need it. Same rules as the website.</summary>
    public sealed class CommandCenterMoney
    {
        public CommandCenterMoney(decimal amount, string currencyCode, int? digits = null)
        {
            var size = Math.Abs(amount);
            var isWhole = Math.Abs(size - Math.Round(size)) < 0.005m;
            var mark = currencyCode switch { "USD" => "$", "EUR" => "€", "GBP" => "£", _ => currencyCode };
            Symbol = amount < 0 && size >= 0.005m ? $"−{mark}" : mark;
            Digits = size.ToString($"N{digits ?? (size >= 1000 || isWhole ? 0 : 2)}", CultureInfo.InvariantCulture);
            Short = mark.Length > 1 ? $"{Symbol} {Digits}" : $"{Symbol}{Digits}";
        }

        public string Symbol { get; }

        public string Digits { get; }

        /// <summary>Both together, such as "$1,830".</summary>
        public string Short { get; }
    }
}
