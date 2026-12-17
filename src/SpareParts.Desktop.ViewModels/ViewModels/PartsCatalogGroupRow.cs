using SpareParts.Domain.Cars;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One catalog group (for example "34 Brakes") of the selected car.</summary>
    public sealed class PartsCatalogGroupRow
    {
        public PartsCatalogGroupRow(UsedCarCatalogGroupDto group)
        {
            GroupCode = group.GroupCode;
            Name = PartsCatalogText.TidyName(group.GroupName);
            PartLines = group.PartLines;
            CountText = PartsCatalogText.Count(group.PartLines);
        }

        public string GroupCode { get; }
        public string Name { get; }
        public int PartLines { get; }
        public string CountText { get; }
        public string Crumb => $"{GroupCode} {Name}";
    }
}
