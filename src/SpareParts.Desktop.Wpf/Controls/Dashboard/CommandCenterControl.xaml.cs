using System.Windows;
using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The home screen, drawn like the website's Command Center.</summary>
    public partial class CommandCenterControl : UserControl
    {
        private const double RoomForWideColumns = 1390;
        private const double RoomForTrendTotal = 1180;

        public static readonly DependencyProperty IsNarrowProperty = DependencyProperty.Register(
            nameof(IsNarrow), typeof(bool), typeof(CommandCenterControl), new PropertyMetadata(false));

        public CommandCenterControl()
        {
            InitializeComponent();
        }

        /// <summary>True when the rows of the queue have no room for their tag.</summary>
        public bool IsNarrow { get => (bool)GetValue(IsNarrowProperty); private set => SetValue(IsNarrowProperty, value); }

        // Same step as the website: the side columns give way to the chart and the queue on a narrower window.
        private void CommandCenterControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            var isWide = ActualWidth >= RoomForWideColumns;
            var isNarrow = ActualWidth < RoomForTrendTotal;
            SalesColumn.Width = new GridLength(isWide ? 396 : isNarrow ? 330 : 350);
            MarginColumn.Width = new GridLength(isWide ? 318 : 290);
            SideColumn.Width = new GridLength(isWide ? 404 : isNarrow ? 340 : 360);
            TrendTotal.Visibility = isNarrow ? Visibility.Collapsed : Visibility.Visible;
            QueueWords.Visibility = TrendTotal.Visibility;
            IsNarrow = isNarrow;
        }
    }
}
