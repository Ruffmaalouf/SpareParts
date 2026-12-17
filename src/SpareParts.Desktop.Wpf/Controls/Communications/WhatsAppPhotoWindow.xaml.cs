using Microsoft.Win32;
using SpareParts.Desktop.Wpf.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A photo of a chat, large, over the whole app window.</summary>
    public partial class WhatsAppPhotoWindow : Window
    {
        private readonly WhatsAppPhotoViewerViewModel _viewer;

        public WhatsAppPhotoWindow(WhatsAppPhotoViewerViewModel viewer, Window? owner)
        {
            InitializeComponent();
            _viewer = viewer;
            DataContext = viewer;
            Owner = owner;
            CoverOwner();
            viewer.PropertyChanged += OnViewerChanged;
            Closed += (_, _) => viewer.PropertyChanged -= OnViewerChanged;
            Loaded += (_, _) => ShowInFilm();
        }

        private void CoverOwner()
        {
            if (Owner?.Content is not FrameworkElement content || PresentationSource.FromVisual(content) is not { } source)
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                return;
            }

            var corner = source.CompositionTarget.TransformFromDevice.Transform(content.PointToScreen(new Point()));
            Left = content.FlowDirection == FlowDirection.RightToLeft ? corner.X - content.ActualWidth : corner.X;
            Top = corner.Y;
            Width = content.ActualWidth;
            Height = content.ActualHeight;
        }

        private void OnViewerChanged(object? sender, PropertyChangedEventArgs e) => ShowInFilm();

        private void ShowInFilm()
            => Dispatcher.BeginInvoke(
                () => (Film.ItemContainerGenerator.ContainerFromItem(_viewer.Current) as FrameworkElement)?.BringIntoView(),
                DispatcherPriority.Background);

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    Close();
                    break;
                case Key.Left:
                    _viewer.PreviousCommand.Execute(null);
                    break;
                case Key.Right:
                    _viewer.NextCommand.Execute(null);
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        // A click beside the photo closes it, as people expect.
        private void Stage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == sender)
            {
                Close();
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_viewer.File is not { } file)
            {
                return;
            }

            var dialog = new SaveFileDialog { Title = "Save photo", FileName = _viewer.FileName, Filter = "Photo|*.jpg|All files|*.*" };
            if (dialog.ShowDialog(this) == true)
            {
                await ChatFileSaver.SaveAsync(dialog.FileName, file);
            }
        }
    }
}
