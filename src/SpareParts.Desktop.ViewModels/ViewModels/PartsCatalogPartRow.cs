using SpareParts.Domain.Cars;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One part line on the selected diagram.</summary>
    public sealed class PartsCatalogPartRow
    {
        public PartsCatalogPartRow(UsedCarCatalogPartDto part)
        {
            Id = part.Id;
            Position = part.Position ?? string.Empty;
            var name = PartsCatalogText.TidyName(part.PartName);
            Name = name.Length > 0 ? name : "—";
            PartNumber = part.PartNumber;
            Quantity = part.Quantity ?? string.Empty;
            Built = PartsCatalogText.BuiltText(part.ProductionDate);
            Note = (part.Comment ?? string.Empty).Trim();
        }

        public long Id { get; }
        public string Position { get; }
        public string Name { get; }
        public string PartNumber { get; }
        public string Quantity { get; }
        public string Built { get; }
        public string Note { get; }
        public bool HasBuilt => Built.Length > 0;
        public bool HasNote => Note.Length > 0;
    }
}
