using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    /// <summary>How many parts are linked to one donor car, and the ones worth the most.</summary>
    public sealed class CarPartsDto
    {
        public int UsedCarId { get; set; }
        public int PartCount { get; set; }
        public IReadOnlyList<PartDto> TopParts { get; set; } = [];
    }
}
