namespace SpareParts.Infrastructure.Services;

/// <summary>The text stored for a photo message, so lists and searches can show it without the photo.</summary>
public static class WhatsAppPhotoLabel
{
    private const string Label = "[Photo]";

    public static string Create(string? caption)
        => string.IsNullOrWhiteSpace(caption) ? Label : $"{Label} {caption.Trim()}";

    public static string ReadCaption(string body)
        => body.StartsWith(Label, StringComparison.Ordinal) ? body[Label.Length..].Trim() : body;
}
