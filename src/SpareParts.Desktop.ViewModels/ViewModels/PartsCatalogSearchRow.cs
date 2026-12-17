using SpareParts.Domain.Cars;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One part number in the search results, with every car and diagram it was found on.</summary>
    public sealed class PartsCatalogSearchRow
    {
        private const int VisibleChips = 2;

        public PartsCatalogSearchRow(string partNumber, IReadOnlyList<UsedCarCatalogSearchLineDto> lines)
        {
            PartNumber = partNumber;
            var first = lines[0];
            var name = PartsCatalogText.TidyName(first.PartName);
            Name = name.Length > 0 ? name : "—";
            Note = PartsCatalogText.ShortNote(first.Comment);
            LongNote = Note.Length == 0 ? (first.Comment ?? string.Empty).Trim() : string.Empty;
            ReplacedBy = lines.Select(line => PartsCatalogText.ReplacedBy(line.Comment)).FirstOrDefault(value => value.Length > 0) ?? string.Empty;
            Quantity = first.Quantity ?? string.Empty;

            var places = lines.Select(line => $"{line.GroupCode}|{line.DiagramCode}").Distinct(StringComparer.Ordinal).Count();
            var where = $"{PartsCatalogText.TidyName(first.GroupName)} › {PartsCatalogText.TidyName(first.DiagramName)}";
            Where = places > 1 ? $"{where} · +{places - 1} more" : where;

            Cars = lines
                .GroupBy(line => line.UsedCarId)
                .Select(group => new PartsCatalogSearchCarRow(group.First()))
                .ToList();
            CarChips = Cars.Take(VisibleChips).ToList();
            MoreCarsText = Cars.Count > VisibleChips ? $"+{Cars.Count - VisibleChips}" : string.Empty;
            OnCarsText = $"ON {Cars.Count} OF YOUR CAR{(Cars.Count == 1 ? string.Empty : "S")}";

            DiagramImageUrl = first.DiagramImageUrl ?? string.Empty;
            DiagramTag = $"DIAGRAM {first.GroupCode} · {first.DiagramCode}";
        }

        public string PartNumber { get; }
        public string Name { get; }
        public string Note { get; }
        public bool HasNote => Note.Length > 0;
        public string LongNote { get; }
        public bool HasLongNote => LongNote.Length > 0 && !HasReplacedBy;
        public string ReplacedBy { get; }
        public bool HasReplacedBy => ReplacedBy.Length > 0;
        public string ReplacedByText => $"REPLACED BY {ReplacedBy}";
        public string Quantity { get; }
        public string Where { get; }
        public IReadOnlyList<PartsCatalogSearchCarRow> Cars { get; }
        public IReadOnlyList<PartsCatalogSearchCarRow> CarChips { get; }
        public string MoreCarsText { get; }
        public bool HasMoreCars => MoreCarsText.Length > 0;
        public string OnCarsText { get; }
        public string DiagramImageUrl { get; }
        public string DiagramTag { get; }

        /// <summary>Older part numbers in the same result set that this number replaces.</summary>
        public string NewerNumberFor { get; set; } = string.Empty;
        public bool HasNewerNumberFor => NewerNumberFor.Length > 0;
    }
}
