namespace SpareParts.Infrastructure.Services;

/// <summary>A photo, voice note or file attached to a WhatsApp message, before it is downloaded.</summary>
public sealed record WhatsAppMediaReference(string MediaType, string Link, string? MimeType, string? FileName);
