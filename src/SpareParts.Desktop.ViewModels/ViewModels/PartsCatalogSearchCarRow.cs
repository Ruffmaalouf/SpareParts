using SpareParts.Domain.Cars;
using System.Globalization;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One of the owner's cars that carries a searched part number, with the diagram it sits on.</summary>
    public sealed class PartsCatalogSearchCarRow
    {
        public PartsCatalogSearchCarRow(UsedCarCatalogSearchLineDto line)
        {
            UsedCarId = line.UsedCarId;
            Mark = PartsCatalogText.BrandMark(line.Brand);
            Name = PartsCatalogText.CarName(line.Brand, line.Model, line.UsedCarId, shortBrand: false);
            ChipLabel = $"UC-{line.UsedCarId.ToString(CultureInfo.InvariantCulture)}";
            ChipName = string.IsNullOrWhiteSpace(line.Model) ? line.Brand : line.Model;
            GroupCode = line.GroupCode ?? string.Empty;
            DiagramCode = line.DiagramCode ?? string.Empty;
            PartNumber = line.PartNumber;
            var year = line.ModelYear > 0 ? line.ModelYear.ToString(CultureInfo.InvariantCulture) + " · " : string.Empty;
            var item = string.IsNullOrWhiteSpace(line.Position) ? string.Empty : $", item {line.Position}";
            Detail = $"{year}{ChipLabel} · {PartsCatalogText.TidyName(line.DiagramName)}{item}";
            QuantityText = string.IsNullOrWhiteSpace(line.Quantity) ? string.Empty : $"×{line.Quantity}";
        }

        public int UsedCarId { get; }
        public string Mark { get; }
        public string Name { get; }
        public string ChipLabel { get; }
        public string ChipName { get; }
        public string GroupCode { get; }
        public string DiagramCode { get; }
        public string PartNumber { get; }
        public string Detail { get; }
        public string QuantityText { get; }
        public bool HasQuantity => QuantityText.Length > 0;
    }
}
