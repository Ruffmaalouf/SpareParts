using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Asks Windows to draw the title bar of the app's separate windows dark, so that they match what is inside them.</summary>
    public static class DarkTitleBar
    {
        private const int UseDarkTitleBar = 20;
        private const int TitleBarColour = 35;
        private const int AlmostBlack = 0x00100E0D;

        /// <summary>From now on every window of the app gets the dark title bar as it opens.</summary>
        public static void UseEverywhere()
            => EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnWindowLoaded));

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not Window { WindowStyle: not WindowStyle.None } window)
            {
                return;
            }

            // Older versions of Windows do not know these settings and simply keep their own title bar.
            var handle = new WindowInteropHelper(window).Handle;
            var on = 1;
            _ = DwmSetWindowAttribute(handle, UseDarkTitleBar, ref on, sizeof(int));
            var colour = AlmostBlack;
            _ = DwmSetWindowAttribute(handle, TitleBarColour, ref colour, sizeof(int));
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }
}
