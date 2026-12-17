using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    /// <summary>Stock counts over every active part, plus the few parts most worth acting on.</summary>
    public sealed class PartsSummaryDto
    {
        public int Total { get; set; }
        public int Available { get; set; }
        public int Reserved { get; set; }

        /// <summary>Nothing left in stock or reserved.</summary>
        public int Sold { get; set; }

        public int LowStock { get; set; }
        public int Demand { get; set; }

        /// <summary>Wanted by a customer and in stock.</summary>
        public int QuoteReady { get; set; }

        /// <summary>Wanted by a customer with nothing in stock or reserved.</summary>
        public int SourceNeeded { get; set; }

        /// <summary>Open customer requests that at least one part matches.</summary>
        public int MatchedRequests { get; set; }

        public int Action { get; set; }
        public int WithoutPrice { get; set; }
        public int DonorParts { get; set; }
        public int MarginWatch { get; set; }
        public IReadOnlyList<PartSearchItemDto> Focus { get; set; } = [];
        public IReadOnlyList<PartSearchItemDto> MostInStock { get; set; } = [];
        public IReadOnlyList<PartCategoryValueDto> TopCategories { get; set; } = [];
    }
}
