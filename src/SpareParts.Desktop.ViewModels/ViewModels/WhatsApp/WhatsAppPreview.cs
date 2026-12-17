namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>The line under a name in the chat list. Icon is null for plain text.</summary>
    public sealed record WhatsAppPreview(string? Icon, string Text);
}
