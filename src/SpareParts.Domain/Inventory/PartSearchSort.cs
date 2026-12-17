using System;
using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    public static class PartSearchSort
    {
        /// <summary>By internal code.</summary>
        public const string Code = "code";

        /// <summary>Parts at or below their minimum stock first, then by internal code.</summary>
        public const string LowStock = "lowstock";

        /// <summary>Parts from a donor car first, then the biggest quantity.</summary>
        public const string Quantity = "quantity";

        /// <summary>Parts without a price first, then wanted parts, then the highest likely price.</summary>
        public const string Pricing = "pricing";

        /// <summary>Wanted, damaged, low-stock and badly priced parts first.</summary>
        public const string Urgent = "urgent";

        private static readonly IReadOnlySet<string> Known = new HashSet<string>(StringComparer.Ordinal)
        {
            Code,
            LowStock,
            Quantity,
            Pricing,
            Urgent
        };

        /// <summary>Returns the known sort, or null when the text is empty or not a sort.</summary>
        public static string? Normalize(string? value)
        {
            var text = (value ?? string.Empty).Trim().ToLowerInvariant();
            return Known.Contains(text) ? text : null;
        }
    }
}
