using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>
    /// Remembers which Command Center alerts were put aside for today, in
    /// %LocalAppData%\SpareParts\Preferences\alerts.json, so they stay away after a restart.
    /// </summary>
    public sealed class CommandCenterAlertStore
    {
        private static readonly TimeSpan Rest = TimeSpan.FromDays(1);

        private readonly string _filePath;
        private readonly Dictionary<string, DateTime> _restingUntil;

        public CommandCenterAlertStore()
            : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpareParts", "Preferences", "alerts.json"))
        {
        }

        public CommandCenterAlertStore(string filePath)
        {
            _filePath = filePath;
            _restingUntil = Load(filePath);
        }

        public bool IsPutAside(string alertId) => _restingUntil.TryGetValue(alertId, out var until) && until > DateTime.UtcNow;

        public void PutAside(string alertId)
        {
            foreach (var old in _restingUntil.Where(entry => entry.Value <= DateTime.UtcNow).Select(entry => entry.Key).ToList())
            {
                _restingUntil.Remove(old);
            }

            _restingUntil[alertId] = DateTime.UtcNow + Rest;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                File.WriteAllText(_filePath, JsonSerializer.Serialize(_restingUntil));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The alert is still hidden until the app closes.
            }
        }

        private static Dictionary<string, DateTime> Load(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    return JsonSerializer.Deserialize<Dictionary<string, DateTime>>(File.ReadAllText(filePath)) ?? new();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                // An unreadable file only means that nothing was put aside.
            }

            return new();
        }
    }
}
