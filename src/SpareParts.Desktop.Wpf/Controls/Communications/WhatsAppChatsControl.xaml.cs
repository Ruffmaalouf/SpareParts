using Microsoft.Win32;
using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.ViewModels;
using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf
{
    public partial class WhatsAppChatsControl : UserControl
    {
        private const double SideFromWidth = 1060;
        private const double WideListFrom = 900;
        private const double WideList = 352;
        private const double NarrowList = 320;
        private const double EndMargin = 60;
        private const string PhotoFilter = "Photos|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp;*.heic;*.tif;*.tiff|All files|*.*";

        public static readonly RoutedCommand OpenPhotoCommand = new(nameof(OpenPhotoCommand), typeof(WhatsAppChatsControl));
        public static readonly RoutedCommand OpenFileCommand = new(nameof(OpenFileCommand), typeof(WhatsAppChatsControl));

        private WhatsAppChatsViewModel? _chats;
        private Window? _window;
        private bool _isAtEnd = true;
        private double? _keepFromEnd;

        public WhatsAppChatsControl()
        {
            InitializeComponent();
            CommandBindings.Add(new CommandBinding(OpenPhotoCommand, (_, e) => OpenPhoto((WhatsAppPhotoViewModel)e.Parameter)));
            CommandBindings.Add(new CommandBinding(OpenFileCommand, async (_, e) => await OpenFileAsync((WhatsAppFileViewModel)e.Parameter)));
            DataContextChanged += (_, _) => Attach(DataContext as WhatsAppChatsViewModel);
            Loaded += (_, _) => AttachWindow(Window.GetWindow(this));
            Unloaded += (_, _) =>
            {
                AttachWindow(null);
            };
            IsVisibleChanged += (_, _) => UpdateLive();
            SizeChanged += (_, _) => Arrange();
        }

        private void Attach(WhatsAppChatsViewModel? chats)
        {
            if (_chats != null)
            {
                _chats.Pause();
                _chats.MessageAdded -= OnMessageAdded;
                _chats.ChatOpened -= OnChatOpened;
                _chats.PropertyChanged -= OnChatsChanged;
            }

            _chats = chats;
            if (_chats != null)
            {
                _chats.MessageAdded += OnMessageAdded;
                _chats.ChatOpened += OnChatOpened;
                _chats.PropertyChanged += OnChatsChanged;
            }

            UpdateLive();
            Arrange();
        }

        private void AttachWindow(Window? window)
        {
            if (_window != null)
            {
                _window.StateChanged -= OnWindowChanged;
                _window.Activated -= OnWindowChanged;
                _window.Deactivated -= OnWindowChanged;
            }

            _window = window;
            if (_window != null)
            {
                _window.StateChanged += OnWindowChanged;
                _window.Activated += OnWindowChanged;
                _window.Deactivated += OnWindowChanged;
            }

            UpdateLive();
        }

        private void OnWindowChanged(object? sender, EventArgs e) => UpdateLive();

        // Hidden chats are not checked, and only a window in front counts as reading.
        private void UpdateLive()
        {
            if (!IsVisible)
            {
                _chats?.StopVoice();
            }

            if (_chats == null)
            {
                return;
            }

            if (IsVisible && _window?.WindowState != WindowState.Minimized)
            {
                _chats.Start();
            }
            else
            {
                _chats.Pause();
            }

            _chats.IsWatched = IsVisible && _window?.IsActive == true;
        }

        private void OnChatsChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(WhatsAppChatsViewModel.HasChat))
            {
                Arrange();
            }
        }

        private void Arrange()
        {
            var hasRoom = ActualWidth >= SideFromWidth;
            Side.Visibility = _chats?.HasChat == true && hasRoom ? Visibility.Visible : Visibility.Collapsed;
            ReplyLine.Visibility = hasRoom ? Visibility.Collapsed : Visibility.Visible;
            ListColumn.Width = new GridLength(ActualWidth >= WideListFrom ? WideList : NarrowList);
        }

        private void OnChatOpened()
        {
            _isAtEnd = true;
            _keepFromEnd = null;
            NewBelow.Visibility = Visibility.Collapsed;
            Dispatcher.BeginInvoke(new Action(() => Composer.Focus()), DispatcherPriority.Input);
        }

        private void OnMessageAdded(bool isMine)
        {
            if (isMine || _isAtEnd)
            {
                ScrollToEnd();
            }
            else
            {
                NewBelow.Visibility = Visibility.Visible;
            }
        }

        private void ScrollToEnd()
        {
            _isAtEnd = true;
            NewBelow.Visibility = Visibility.Collapsed;
            Messages.ScrollToEnd();
        }

        private void Messages_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.OriginalSource != Messages)
            {
                return;
            }

            if (e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0)
            {
                _isAtEnd = Messages.VerticalOffset >= Messages.ScrollableHeight - EndMargin;
                if (_isAtEnd)
                {
                    NewBelow.Visibility = Visibility.Collapsed;
                }
            }
            else if (_keepFromEnd is { } fromEnd && e.ExtentHeightChange != 0)
            {
                // Older messages came in above: stay at the message that was being read.
                _keepFromEnd = null;
                Messages.ScrollToVerticalOffset(Messages.ExtentHeight - fromEnd);
            }
            else if (_isAtEnd)
            {
                Messages.ScrollToEnd();
            }
        }

        private void Older_Click(object sender, RoutedEventArgs e)
        {
            _isAtEnd = false;
            _keepFromEnd = Messages.ExtentHeight - Messages.VerticalOffset;
        }

        private void NewBelow_Click(object sender, RoutedEventArgs e) => ScrollToEnd();

        private void Filter_Checked(object sender, RoutedEventArgs e)
        {
            if (_chats != null && sender is RadioButton { Tag: WhatsAppChatFilter filter })
            {
                _chats.Filter = filter;
            }
        }

        private async void Composer_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_chats == null)
            {
                return;
            }

            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
            {
                e.Handled = true;
                await _chats.SendAsync();
            }
            else if ((e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control) || (e.Key == Key.Insert && Keyboard.Modifiers == ModifierKeys.Shift))
            {
                e.Handled = PastePhotos(_chats);
            }
        }

        // Copied photos are added to the message; copied words are pasted by the box itself.
        private static bool PastePhotos(WhatsAppChatsViewModel chats)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    return false;
                }

                if (Clipboard.ContainsFileDropList())
                {
                    _ = chats.AddPhotosAsync(Clipboard.GetFileDropList().Cast<string>().ToList());
                    return true;
                }

                if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } picture)
                {
                    _ = chats.AddPictureAsync(picture);
                    return true;
                }
            }
            catch (ExternalException)
            {
                // Another program is holding the clipboard.
            }

            return false;
        }

        private async void AddPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Title = "Add photos", Filter = PhotoFilter, Multiselect = true };
            if (_chats != null && dialog.ShowDialog(_window) == true)
            {
                await _chats.AddPhotosAsync(dialog.FileNames);
                Composer.Focus();
            }
        }

        private void GalleryPhoto_Click(object sender, RoutedEventArgs e) => OpenPhoto((WhatsAppPhotoViewModel)((FrameworkElement)sender).DataContext);

        private void OpenPhoto(WhatsAppPhotoViewModel photo)
        {
            if (_chats == null || !photo.CanOpen)
            {
                return;
            }

            var viewer = _chats.CreateViewer(photo, SessionContext.CurrentUser?.FullName);
            new WhatsAppPhotoWindow(viewer, _window).ShowDialog();
            viewer.Close();
        }

        private async Task OpenFileAsync(WhatsAppFileViewModel file)
        {
            if (file.IsVideo)
            {
                await file.PlayVideoAsync();
                return;
            }

            var name = string.Concat(file.Title.Split(Path.GetInvalidFileNameChars()));
            var dialog = new SaveFileDialog { Title = "Save file", FileName = name, Filter = "All files|*.*" };
            if (dialog.ShowDialog(_window) != true)
            {
                return;
            }

            var content = await file.LoadAsync();
            if (content != null)
            {
                await ChatFileSaver.SaveAsync(dialog.FileName, content);
            }
        }

        private void NewChat_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue)
            {
                Dispatcher.BeginInvoke(new Action(() => NewPhoneBox.Focus()), DispatcherPriority.Input);
            }
        }

        private void NewChat_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key is Key.Escape or Key.Enter)
            {
                e.Handled = true;
                (e.Key == Key.Escape ? _chats?.CancelNewChatCommand : _chats?.StartChatCommand)?.Execute(null);
            }
        }
    }
}
