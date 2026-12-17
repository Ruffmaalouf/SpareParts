using SpareParts.Desktop.Wpf.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>A photo of a chat. It is only fetched once it is about to be seen.</summary>
    public sealed class ChatPhotoTile : Button
    {
        private const double Near = 300;
        private ScrollViewer? _scroller;

        public ChatPhotoTile()
        {
            Loaded += (_, _) =>
            {
                _scroller = FindScroller();
                if (_scroller != null)
                {
                    _scroller.ScrollChanged += OnScrollChanged;
                }

                LoadSoon();
            };
            Unloaded += (_, _) =>
            {
                if (_scroller != null)
                {
                    _scroller.ScrollChanged -= OnScrollChanged;
                    _scroller = null;
                }
            };
            DataContextChanged += (_, _) => LoadSoon();
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e) => LoadWhenNear();

        // A chat opens at its end, so wait until it has scrolled there before deciding what is in sight.
        private void LoadSoon() => Dispatcher.BeginInvoke(new Action(LoadWhenNear), DispatcherPriority.Background);

        private void LoadWhenNear()
        {
            if (!IsVisible || DataContext is not WhatsAppPhotoViewModel photo)
            {
                return;
            }

            if (_scroller != null && _scroller.IsAncestorOf(this))
            {
                var place = TransformToAncestor(_scroller).TransformBounds(new Rect(RenderSize));
                var sight = new Rect(_scroller.RenderSize);
                sight.Inflate(Near, Near);
                if (!sight.IntersectsWith(place))
                {
                    return;
                }
            }

            _ = photo.LoadAsync();
        }

        private ScrollViewer? FindScroller()
        {
            DependencyObject? parent = this;
            while (parent != null)
            {
                parent = VisualTreeHelper.GetParent(parent);
                if (parent is ScrollViewer scroller)
                {
                    return scroller;
                }
            }

            return null;
        }
    }
}
