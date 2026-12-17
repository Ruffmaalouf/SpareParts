using System.ComponentModel.DataAnnotations;

namespace SpareParts.Domain.Inventory
{
    public sealed class SetPartPriceRequest
    {
        [Range(0.01, 10_000_000)]
        public decimal SalePrice { get; set; }
    }
}
