using SpareParts.Desktop.Wpf.Helpers;
using System;
using System.IO;
using System.Threading.Tasks;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>Saves a photo or file of a chat where the user chose, and says whether that worked.</summary>
    internal static class ChatFileSaver
    {
        public static async Task SaveAsync(string path, byte[] content)
        {
            try
            {
                await File.WriteAllBytesAsync(path, content);
                AppNotificationCenter.Instance.Publish($"✓ Saved {Path.GetFileName(path)}", true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                AppNotificationCenter.Instance.Publish($"✗ Could not save {Path.GetFileName(path)}: {exception.Message}", false);
            }
        }
    }
}
