using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    /// <summary>A part as every screen knows it, plus what the search found out about it.</summary>
    public sealed class PartSearchItemDto : PartDto
    {
        /// <summary>The part name without the car it came from.</summary>
        public string ShortName { get; set; } = string.Empty;

        public string CarName { get; set; } = string.Empty;

        /// <summary>The make of the car the part came from, not the part's own brand.</summary>
        public string BrandName { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Where the part sits in the manufacturer catalog, for example "Headlight · pos 01".</summary>
        public string Place { get; set; } = string.Empty;

        /// <summary>What tells this part apart from a similar one, for example "180A" or "until 04/2010".</summary>
        public string Detail { get; set; } = string.Empty;

        /// <summary>How many open customer requests this part matches. Filled only when the search looks at requests.</summary>
        public int DemandCount { get; set; }

        /// <summary>The open customer requests behind <see cref="DemandCount"/>.</summary>
        public IReadOnlyList<int> RequestIds { get; set; } = [];

        /// <summary>The latest sale, filled only when nothing is left in stock.</summary>
        public string? SoldInvoiceNumber { get; set; }
        public decimal? SoldPrice { get; set; }
        public string? SoldCurrency { get; set; }
    }
}
