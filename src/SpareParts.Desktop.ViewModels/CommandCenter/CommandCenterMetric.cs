namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>A small titled number on a line of the action queue.</summary>
    public sealed record CommandCenterMetric(string Label, string Text, string Unit = "", CommandCenterTone Tone = CommandCenterTone.Plain);
}
