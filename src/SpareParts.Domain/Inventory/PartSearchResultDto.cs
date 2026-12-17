using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    /// <summary>One page of matching parts. <see cref="Brands"/> and <see cref="Categories"/> are sent with the first page only.</summary>
    public sealed class PartSearchResultDto
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }

        /// <summary>Matches before the brand and category filters.</summary>
        public int AllCount { get; set; }

        public IReadOnlyList<PartSearchItemDto> Items { get; set; } = [];
        public IReadOnlyList<PartSearchFacetDto> Brands { get; set; } = [];
        public IReadOnlyList<PartSearchFacetDto> Categories { get; set; } = [];
    }
}
