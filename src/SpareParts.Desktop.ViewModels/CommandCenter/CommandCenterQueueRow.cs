using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One line of the action queue.</summary>
    public sealed class CommandCenterQueueRow
    {
        public required CommandCenterQueueGroup Group { get; init; }
        public required string Icon { get; init; }
        public required string Tag { get; init; }
        public required string Title { get; init; }
        public required string Detail { get; init; }
        public required string ActionText { get; init; }
        public required ICommand Action { get; init; }
        public CommandCenterTone Tone { get; init; }

        /// <summary>Part number shown in a small frame behind the detail text.</summary>
        public string Code { get; init; } = string.Empty;

        public CommandCenterMetric? First { get; init; }
        public CommandCenterMetric? Second { get; init; }

        /// <summary>Hides the line for today; only server alerts can be put aside.</summary>
        public ICommand? Dismiss { get; init; }

        public bool CanDismiss => Dismiss != null;

        /// <summary>Place in the list as shown, from 1.</summary>
        public int Number { get; set; }

        public string NumberText => Number.ToString("00");

        /// <summary>The first line gets the red button when it is urgent.</summary>
        public bool IsTop => Number == 1 && Tone == CommandCenterTone.Red;
    }
}
