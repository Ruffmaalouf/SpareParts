using System;
using System.Collections.Generic;
using System.IO;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Windows plays sound and video from files only. These are removed as soon as they are no longer played.</summary>
    internal sealed class WhatsAppTempFiles
    {
        private static readonly string Folder = Path.Combine(Path.GetTempPath(), "SparePartsWhatsApp");
        private static readonly TimeSpan OldAge = TimeSpan.FromDays(1);
        private readonly List<string> _files = [];

        public string Write(byte[] content, string extension)
        {
            Directory.CreateDirectory(Folder);
            AddOldFiles();
            var file = Path.Combine(Folder, Guid.NewGuid().ToString("N") + extension);
            File.WriteAllBytes(file, content);
            _files.Add(file);
            return file;
        }

        // Left behind when the app was closed while something was playing.
        private void AddOldFiles()
        {
            foreach (var file in Directory.EnumerateFiles(Folder))
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(file) > OldAge && !_files.Contains(file))
                {
                    _files.Add(file);
                }
            }
        }

        public void DeleteAll()
        {
            _files.RemoveAll(file =>
            {
                try
                {
                    File.Delete(file);
                    return true;
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // Still held by the player; the next clean-up takes it.
                    return false;
                }
            });
        }
    }
}
