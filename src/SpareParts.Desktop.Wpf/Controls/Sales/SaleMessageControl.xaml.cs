using System.Windows.Controls;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Shows the latest activity message in one line on the sale screens.</summary>
    public partial class SaleMessageControl : UserControl
    {
        public SaleMessageControl()
        {
            InitializeComponent();
            DataContext = AppNotificationCenter.Instance.Messages;
        }
    }
}
