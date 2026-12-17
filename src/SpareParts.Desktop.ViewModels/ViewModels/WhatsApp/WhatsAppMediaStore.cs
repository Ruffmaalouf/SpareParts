using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>Fetches photos, voice notes and files from the server once and keeps the recent ones in memory.</summary>
    public sealed class WhatsAppMediaStore
    {
        private const int MaxFiles = 150;
        private const int MaxKeptBytes = 8 * 1024 * 1024;
        private const int AtTheSameTime = 4;

        private readonly ICrudApiClient _api;
        private readonly SemaphoreSlim _places = new(AtTheSameTime);
        private readonly object _gate = new();
        private readonly Dictionary<int, Task<byte[]>> _files = [];
        private readonly List<int> _oldestFirst = [];

        public WhatsAppMediaStore(ICrudApiClient api)
        {
            _api = api;
        }

        public async Task<byte[]> LoadAsync(int messageId)
        {
            Task<byte[]>? file;
            lock (_gate)
            {
                if (!_files.TryGetValue(messageId, out file))
                {
                    file = FetchAsync(messageId);
                    _files[messageId] = file;
                }

                _oldestFirst.Remove(messageId);
                _oldestFirst.Add(messageId);
                if (_oldestFirst.Count > MaxFiles)
                {
                    Forget(_oldestFirst[0]);
                }
            }

            try
            {
                var content = await file;
                if (content.Length > MaxKeptBytes)
                {
                    ForgetLater(messageId);
                }

                return content;
            }
            catch
            {
                // The next try must ask the server again.
                ForgetLater(messageId);
                throw;
            }
        }

        private async Task<byte[]> FetchAsync(int messageId)
        {
            await _places.WaitAsync();
            try
            {
                return await _api.GetBytesAsync($"api/communications/whatsapp/messages/{messageId}/media");
            }
            finally
            {
                _places.Release();
            }
        }

        private void ForgetLater(int messageId)
        {
            lock (_gate)
            {
                Forget(messageId);
            }
        }

        private void Forget(int messageId)
        {
            _files.Remove(messageId);
            _oldestFirst.Remove(messageId);
        }
    }
}
