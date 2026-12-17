using System;
using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    public static class PartSearchStatus
    {
        public const string Available = "available";
        public const string Reserved = "reserved";
        public const string Sold = "sold";
        public const string LowStock = "lowstock";
        public const string Demand = "demand";
        public const string Action = "action";
        public const string Damaged = "damaged";

        /// <summary>Linked to a donor car.</summary>
        public const string Donor = "donor";

        /// <summary>Wanted by a customer and in stock.</summary>
        public const string QuoteReady = "quoteready";

        /// <summary>Wanted by a customer with nothing in stock or reserved.</summary>
        public const string SourceNeeded = "source";

        /// <summary>No price, below the usual price, or too close to the cost.</summary>
        public const string MarginWatch = "margin";

        private static readonly IReadOnlySet<string> Known = new HashSet<string>(StringComparer.Ordinal)
        {
            Available,
            Reserved,
            Sold,
            LowStock,
            Demand,
            Action,
            Damaged,
            Donor,
            QuoteReady,
            SourceNeeded,
            MarginWatch
        };

        /// <summary>Returns the known status, or null when the text is empty or not a status.</summary>
        public static string? Normalize(string? value)
        {
            var text = (value ?? string.Empty).Trim().ToLowerInvariant();
            return Known.Contains(text) ? text : null;
        }
    }
}
