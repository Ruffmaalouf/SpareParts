using System.Collections.Generic;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A titled group of screens in the "All screens" menu.</summary>
    public sealed class ShellScreenGroup
    {
        public ShellScreenGroup(string title, IReadOnlyList<ShellScreen> screens)
        {
            Title = title;
            Screens = screens;
        }

        public string Title { get; }

        public IReadOnlyList<ShellScreen> Screens { get; }

        public string CountText => Screens.Count.ToString("00");
    }
}
