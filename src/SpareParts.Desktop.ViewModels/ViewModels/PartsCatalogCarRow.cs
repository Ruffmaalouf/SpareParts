using SpareParts.Domain.Cars;
using System.Globalization;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One used car that has a manufacturer parts catalog loaded.</summary>
    public sealed class PartsCatalogCarRow
    {
        public PartsCatalogCarRow(UsedCarCatalogCarDto car)
        {
            UsedCarId = car.UsedCarId;
            Mark = PartsCatalogText.BrandMark(car.Brand);
            Name = PartsCatalogText.CarName(car.Brand, car.Model, car.UsedCarId, shortBrand: true);
            FullName = PartsCatalogText.CarName(car.Brand, car.Model, car.UsedCarId, shortBrand: false);
            UcLabel = $"UC-{car.UsedCarId.ToString(CultureInfo.InvariantCulture)}";
            var year = car.ModelYear > 0 ? car.ModelYear.ToString(CultureInfo.InvariantCulture) : "—";
            SubTitle = $"{year} · {UcLabel}";
            Meta = string.IsNullOrWhiteSpace(car.CatalogModel) ? year : $"{year} · catalog model {car.CatalogModel}";
            VinNumber = car.VinNumber ?? string.Empty;
            PartLines = car.PartLines;
            PartLinesText = PartsCatalogText.Count(car.PartLines);
            PartNumbersText = PartsCatalogText.Count(car.PartNumbers);
            DiagramsText = PartsCatalogText.Count(car.Diagrams);
        }

        public int UsedCarId { get; }
        public string Mark { get; }
        public string Name { get; }
        public string FullName { get; }
        public string UcLabel { get; }
        public string SubTitle { get; }
        public string Meta { get; }
        public string VinNumber { get; }
        public bool HasVin => VinNumber.Length > 0;
        public int PartLines { get; }
        public string PartLinesText { get; }
        public string PartNumbersText { get; }
        public string DiagramsText { get; }
    }
}
