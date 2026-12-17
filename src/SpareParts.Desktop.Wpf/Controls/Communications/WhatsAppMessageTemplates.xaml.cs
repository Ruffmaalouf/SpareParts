using SpareParts.Desktop.Wpf.ViewModels;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    public partial class WhatsAppMessageTemplates : ResourceDictionary
    {
        public WhatsAppMessageTemplates()
        {
            InitializeComponent();
        }

        private void Photo_Click(object sender, RoutedEventArgs e) => Pass(WhatsAppChatsControl.OpenPhotoCommand, sender);

        private void File_Click(object sender, RoutedEventArgs e) => Pass(WhatsAppChatsControl.OpenFileCommand, sender);

        private static void Pass(RoutedCommand command, object sender)
            => command.Execute(((FrameworkElement)sender).DataContext, (IInputElement)sender);

        private void CopyWords_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: WhatsAppMessageItemViewModel { Text: { Length: > 0 } words } })
            {
                return;
            }

            try
            {
                Clipboard.SetText(words);
            }
            catch (ExternalException)
            {
                // Another program is holding the clipboard; the user can simply press Copy again.
            }
        }
    }
}
