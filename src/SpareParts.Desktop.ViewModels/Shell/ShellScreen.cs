using SpareParts.Desktop.Wpf.Helpers;
using System.ComponentModel;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>One entry of the side bar or of the "All screens" menu.</summary>
    public sealed class ShellScreen : INotifyPropertyChanged
    {
        private bool _isActive;
        private bool _hasAlert;

        public ShellScreen(string name, string icon, ICommand open, AppScreen? screen = null)
        {
            Name = name;
            Icon = icon;
            Open = open;
            Screen = screen;
        }

        public string Name { get; }

        /// <summary>Name of the line icon in M3IconSet.</summary>
        public string Icon { get; }

        public ICommand Open { get; }

        /// <summary>The screen it leads to; empty for the management panel, which lies over the current screen.</summary>
        public AppScreen? Screen { get; }

        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (_isActive == value) return;
                _isActive = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsActive)));
            }
        }

        /// <summary>A red dot: something new is waiting there.</summary>
        public bool HasAlert
        {
            get => _hasAlert;
            set
            {
                if (_hasAlert == value) return;
                _hasAlert = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasAlert)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
