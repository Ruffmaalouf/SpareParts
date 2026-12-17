using System.Windows.Controls;
using System.Windows.Input;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>The sale being made: customer, parts, payment and the button that creates the invoice.</summary>
    public partial class SaleCartControl : UserControl
    {
        public SaleCartControl()
        {
            InitializeComponent();
        }

        private void Amount_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox box) box.SelectAll();
        }
    }
}
