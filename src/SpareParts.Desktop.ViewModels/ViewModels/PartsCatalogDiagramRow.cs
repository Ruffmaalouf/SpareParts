using SpareParts.Domain.Cars;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One exploded-view diagram inside the selected catalog group.</summary>
    public sealed class PartsCatalogDiagramRow
    {
        public PartsCatalogDiagramRow(UsedCarCatalogDiagramDto diagram)
        {
            DiagramCode = diagram.DiagramCode;
            Name = PartsCatalogText.TidyName(diagram.DiagramName);
            PartLines = diagram.PartLines;
            ImageUrl = diagram.DiagramImageUrl ?? string.Empty;
        }

        public string DiagramCode { get; }
        public string Name { get; }
        public int PartLines { get; }
        public string ImageUrl { get; }
        public string Tag => $"DIAGRAM {DiagramCode}";
    }
}
