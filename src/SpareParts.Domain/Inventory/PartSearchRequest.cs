using System.ComponentModel.DataAnnotations;

namespace SpareParts.Domain.Inventory
{
    /// <summary>Filters for finding parts by name, part number, code or barcode without loading the whole list.</summary>
    public sealed class PartSearchRequest
    {
        public const int MaxPageSize = 250;

        [MaxLength(100)]
        public string? Q { get; set; }

        /// <summary>Also looks in the notes, the donor car's location and supplier, and the matching customer requests.</summary>
        public bool Wide { get; set; }

        public int? PartId { get; set; }

        /// <summary>Only these parts; every part when empty.</summary>
        [MaxLength(MaxPageSize)]
        public int[]? Ids { get; set; }

        public int? UsedCarId { get; set; }

        /// <summary>Only parts that are not linked to a car.</summary>
        public bool Unassigned { get; set; }

        /// <summary>Counts stock in this warehouse only; every warehouse when empty.</summary>
        public int? WarehouseId { get; set; }

        [MaxLength(100)]
        public string? Brand { get; set; }

        /// <summary>Part of the donor car's location name.</summary>
        [MaxLength(100)]
        public string? Location { get; set; }

        public int? CategoryId { get; set; }
        public PartCondition? Condition { get; set; }
        public bool InStock { get; set; }
        public bool WithPrice { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        /// <summary>One of <see cref="PartSearchStatus"/>; empty for all parts.</summary>
        [MaxLength(20)]
        public string? Status { get; set; }

        /// <summary>One of <see cref="PartSearchSort"/>; best match first when empty.</summary>
        [MaxLength(20)]
        public string? Sort { get; set; }

        /// <summary>Fills in which open customer requests each part matches.</summary>
        public bool WithDemand { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
}
