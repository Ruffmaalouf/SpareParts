using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Communications;

namespace SpareParts.ManagementTests.WhatsApp;

/// <summary>Answers like the chat API and remembers what was asked.</summary>
internal sealed class ChatApiStandIn : ICrudApiClient
{
    public List<CommunicationConversationDto> Chats { get; } = [];

    public List<CommunicationConversationMessageDto> Messages { get; } = [];

    public List<string> Calls { get; } = [];

    public List<object> Payloads { get; } = [];

    public string Version { get; set; } = "1";

    public bool IsLinked { get; set; } = true;

    /// <summary>Decides what happens to a message that is sent. The default accepts it.</summary>
    public Func<SendBusinessMessageRequest, Task<SendBusinessMessageResponse>> OnSend { get; set; }
        = request => Task.FromResult(new SendBusinessMessageResponse { RecipientPhone = request.RecipientPhoneOverride ?? string.Empty });

    public Task<List<T>> GetAllAsync<T>(string url)
    {
        Calls.Add(url);
        return Task.FromResult(typeof(T) == typeof(CommunicationConversationDto)
            ? Chats.Cast<T>().ToList()
            : Messages.Cast<T>().ToList());
    }

    public Task<T> GetAsync<T>(string url) where T : notnull
    {
        Calls.Add(url);
        return Task.FromResult((T)(object)new WhatsAppChatStateDto { IsLinked = IsLinked, Version = Version });
    }

    public Task PostAsync(string url, object payload)
    {
        Calls.Add(url);
        Payloads.Add(payload);
        return Task.CompletedTask;
    }

    public async Task<TResponse> PostAsync<TResponse>(string url, object payload) where TResponse : notnull
    {
        Calls.Add(url);
        Payloads.Add(payload);
        return (TResponse)(object)await OnSend((SendBusinessMessageRequest)payload);
    }

    public Task PutAsync(string url, object payload) => throw new NotSupportedException();

    public Task DeleteAsync(string url) => throw new NotSupportedException();

    public Task<byte[]> GetBytesAsync(string url) => Task.FromResult(Array.Empty<byte>());
}
