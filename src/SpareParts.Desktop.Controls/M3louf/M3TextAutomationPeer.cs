using System.Windows.Automation.Peers;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Lets screen readers read <see cref="M3Text"/> the way they read any other text.</summary>
    public sealed class M3TextAutomationPeer : FrameworkElementAutomationPeer
    {
        public M3TextAutomationPeer(M3Text owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

        protected override string GetClassNameCore() => nameof(M3Text);

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? ((M3Text)Owner).Text ?? string.Empty : name;
        }
    }
}
