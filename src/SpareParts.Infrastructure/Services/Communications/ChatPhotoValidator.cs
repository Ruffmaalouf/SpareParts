using SpareParts.Domain.Communications;

namespace SpareParts.Infrastructure.Services;

/// <summary>WhatsApp's own rules for a photo in a chat: one JPEG or PNG of at most 5 MB.</summary>
public static class ChatPhotoValidator
{
    public const int MaxPhotoBytes = 5 * 1024 * 1024;

    public static void Validate(IReadOnlyList<CommunicationAttachmentDto> attachments)
    {
        if (attachments.Count != 1)
        {
            throw new ValidationException("Send one photo per message.");
        }

        var photo = attachments[0];
        var encoded = photo.Base64Content ?? string.Empty;
        if (encoded.Length > (MaxPhotoBytes / 3 * 4) + 4)
        {
            throw new ValidationException("The photo is too large. WhatsApp accepts up to 5 MB.");
        }

        var content = new byte[encoded.Length];
        if (!Convert.TryFromBase64String(encoded, content, out var length) || length == 0)
        {
            throw new ValidationException("The photo could not be read.");
        }

        // The type is taken from the file itself, so a renamed file is refused here, not by WhatsApp.
        photo.MimeType = content.AsSpan(0, length) switch
        {
            [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
            [0x89, 0x50, 0x4E, 0x47, ..] => "image/png",
            _ => throw new ValidationException("WhatsApp only accepts JPEG and PNG photos.")
        };
    }
}
