using System.Collections.Generic;

namespace SpareParts.Domain.Inventory
{
    /// <summary>The linked parts of every donor car in short, without sending the parts themselves.</summary>
    public sealed class PartsByCarDto
    {
        public IReadOnlyList<CarPartsDto> Cars { get; set; } = [];

        /// <summary>The parts worth the most among those not linked to any car.</summary>
        public IReadOnlyList<PartDto> UnassignedTopParts { get; set; } = [];
    }
}
