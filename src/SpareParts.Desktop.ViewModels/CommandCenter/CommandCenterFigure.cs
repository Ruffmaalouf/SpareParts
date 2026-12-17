using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One cell of the strip under the day's sales: cash, receivables, stock value, low stock, dead stock.</summary>
    public sealed class CommandCenterFigure
    {
        public required string Label { get; init; }
        public required string Icon { get; init; }
        public required ICommand Open { get; init; }
        public string Symbol { get; init; } = string.Empty;
        public string Value { get; init; } = "--";
        public string Note { get; init; } = string.Empty;
        public CommandCenterTone Tone { get; init; }

        /// <summary>Change against the day before, such as "4.2%"; empty when the server sent none.</summary>
        public string Delta { get; init; } = string.Empty;

        public bool IsDown { get; init; }

        public bool HasDot => Tone != CommandCenterTone.Plain;

        /// <summary>What a screen reader says for this cell.</summary>
        public string SpokenText => $"{Label} {Symbol}{Value} {Note}".TrimEnd();
    }
}
