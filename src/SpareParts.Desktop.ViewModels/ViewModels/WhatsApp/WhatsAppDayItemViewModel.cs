namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>The line between two days of a chat.</summary>
    public sealed record WhatsAppDayItemViewModel(string Label)
    {
        public string Heading => Label.ToUpperInvariant();
    }
}
