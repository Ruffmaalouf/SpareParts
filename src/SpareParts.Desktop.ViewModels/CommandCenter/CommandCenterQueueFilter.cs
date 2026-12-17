namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A plate above the action queue, such as "Unpaid 4".</summary>
    public sealed record CommandCenterQueueFilter(CommandCenterQueueGroup Group, string Text, bool IsOn);
}
