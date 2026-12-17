using System;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Shows each new app message for a few seconds. Older ones stay in the list behind the bell.</summary>
    public partial class ShellToast : UserControl
    {
        private static readonly TimeSpan SuccessTime = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan ProblemTime = TimeSpan.FromSeconds(12);
        private readonly DispatcherTimer _timer = new();

        public ShellToast()
        {
            InitializeComponent();
            _timer.Tick += (_, _) => Hide();
            Loaded += (_, _) => AppNotificationCenter.Instance.Messages.CollectionChanged += OnMessagesChanged;
            Unloaded += (_, _) => AppNotificationCenter.Instance.Messages.CollectionChanged -= OnMessagesChanged;
        }

        private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action != NotifyCollectionChangedAction.Add || e.NewItems?.OfType<StatusMessage>().FirstOrDefault() is not { } message)
            {
                return;
            }

            DataContext = message;
            Visibility = Visibility.Visible;
            _timer.Stop();
            _timer.Interval = message.IsSuccess ? SuccessTime : ProblemTime;
            _timer.Start();
        }

        private void HideButton_Click(object sender, RoutedEventArgs e) => Hide();

        private void Hide()
        {
            _timer.Stop();
            Visibility = Visibility.Collapsed;
        }
    }
}
