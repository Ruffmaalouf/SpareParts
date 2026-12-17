using SpareParts.Desktop.Wpf;
using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Communications;
using Xunit;

namespace SpareParts.ManagementTests.WhatsApp;

public sealed class WhatsAppChatsViewModelTests
{
    private const string ReadRoute = "api/communications/conversations/read";
    private readonly ChatApiStandIn _api = new();
    private readonly List<(string Kind, int Id)> _opened = [];

    [Fact]
    public async Task Chats_are_loaded_again_only_when_something_changed()
    {
        _api.Chats.Add(ChatSamples.Chat());
        var chats = Create();

        await chats.CheckAsync();
        await chats.CheckAsync();
        Assert.Single(_api.Calls, call => call.Contains("/conversations?"));

        _api.Version = "2";
        await chats.CheckAsync();
        Assert.Equal(2, _api.Calls.Count(call => call.Contains("/conversations?")));
    }

    [Fact]
    public async Task Only_a_chat_somebody_is_looking_at_is_marked_as_read()
    {
        _api.Chats.Add(ChatSamples.Chat(unread: 2));
        _api.Messages.Add(ChatSamples.Message(41, ChatSamples.Now));
        var chats = Create();
        chats.Start();
        await chats.CheckAsync();

        chats.Open(ChatSamples.Phone);
        Assert.DoesNotContain(ReadRoute, _api.Calls);
        Assert.Equal(1, chats.UnreadChats);

        chats.IsWatched = true;
        var read = Assert.IsType<MarkConversationReadRequest>(Assert.Single(_api.Payloads));
        Assert.Equal((ChatSamples.Phone, 41), (read.Phone, read.LastMessageId));
        Assert.Equal(0, chats.UnreadChats);
        chats.Pause();
    }

    [Fact]
    public async Task A_message_on_its_way_shows_once_and_stops_the_live_check()
    {
        _api.Chats.Add(ChatSamples.Chat());
        var chats = Create();
        await chats.CheckAsync();
        chats.Open(ChatSamples.Phone);
        var answer = new TaskCompletionSource<SendBusinessMessageResponse>();
        _api.OnSend = _ => answer.Task;
        chats.Draft.Text = "Yes, I have them";

        var sending = chats.SendAsync();
        Assert.Equal("Sending", Assert.Single(chats.Thread.OfType<WhatsAppMessageItemViewModel>()).Ticks);
        Assert.Equal(string.Empty, chats.Draft.Text);

        _api.Messages.Add(ChatSamples.Message(50, ChatSamples.Now, isInbound: false, body: "Yes, I have them"));
        _api.Version = "2";
        await chats.CheckAsync();
        Assert.Single(chats.Thread.OfType<WhatsAppMessageItemViewModel>());

        answer.SetResult(new SendBusinessMessageResponse { RecipientPhone = ChatSamples.Phone });
        await sending;
        Assert.Equal("Sent", Assert.Single(chats.Thread.OfType<WhatsAppMessageItemViewModel>()).Ticks);
    }

    [Fact]
    public async Task Words_that_could_not_be_sent_come_back_into_the_writing_box()
    {
        _api.Chats.Add(ChatSamples.Chat());
        var chats = Create();
        await chats.CheckAsync();
        chats.Open(ChatSamples.Phone);
        _api.OnSend = _ => throw new ApiClientException("refused", "WhatsApp is not linked.");
        chats.Draft.Text = "Yes, I have them";

        await chats.SendAsync();

        Assert.Equal("Yes, I have them", chats.Draft.Text);
        Assert.Equal("WhatsApp is not linked.", chats.ComposerProblem);
        Assert.Empty(chats.Thread);
    }

    [Fact]
    public async Task A_number_typed_the_local_way_moves_to_the_real_chat()
    {
        _api.Chats.Add(ChatSamples.Chat());
        _api.Messages.Add(ChatSamples.Message(1, ChatSamples.Now));
        var chats = Create();
        await chats.CheckAsync();

        chats.NewChatCommand.Execute(null);
        chats.NewPhone = "03 884 219";
        chats.StartChatCommand.Execute(null);

        Assert.False(chats.IsAddingChat);
        Assert.Equal("Rami Haddad", chats.PersonName);
        Assert.Equal("+961 3 884 219", chats.PersonPhone);

        // The name stays when a search takes the chat out of the list.
        _api.Chats.Clear();
        _api.Version = "2";
        await chats.CheckAsync();
        Assert.Equal("Rami Haddad", chats.PersonName);
    }

    [Fact]
    public void A_short_number_does_not_start_a_chat()
    {
        var chats = Create();
        chats.NewChatCommand.Execute(null);
        chats.NewPhone = "0388";

        chats.StartChatCommand.Execute(null);

        Assert.True(chats.IsAddingChat);
        Assert.Equal("Write the full phone number.", chats.NewProblem);
        Assert.False(chats.HasChat);
    }

    [Fact]
    public async Task Filters_keep_only_the_chats_they_name()
    {
        _api.Chats.Add(ChatSamples.Chat(unread: 1));
        _api.Chats.Add(ChatSamples.Chat("+4930123456", "Autohaus Keller", "Supplier"));
        _api.Chats.Add(ChatSamples.Chat("+96170000112", "", "Manual"));
        var chats = Create();
        await chats.CheckAsync();

        Assert.Equal(3, chats.Chats.Count);
        chats.Filter = WhatsAppChatFilter.Suppliers;
        Assert.Equal("Autohaus Keller", Assert.Single(chats.Chats).Name);
        chats.Filter = WhatsAppChatFilter.Unread;
        Assert.Equal("Rami Haddad", Assert.Single(chats.Chats).Name);
        chats.Filter = WhatsAppChatFilter.Clients;
        Assert.Equal("Rami Haddad", Assert.Single(chats.Chats).Name);
    }

    [Fact]
    public async Task The_person_can_be_opened_only_when_the_shop_knows_them()
    {
        _api.Chats.Add(ChatSamples.Chat());
        _api.Chats.Add(ChatSamples.Chat("+96170000112", "", "Manual"));
        var chats = Create();
        await chats.CheckAsync();

        chats.Open("+96170000112");
        Assert.False(chats.CanOpenPerson);

        chats.Open(ChatSamples.Phone);
        chats.OpenPersonCommand.Execute(null);
        Assert.Equal(("Customer", 2), Assert.Single(_opened));
    }

    [Fact]
    public async Task Try_again_sends_the_same_message_again()
    {
        var failed = ChatSamples.Message(9, ChatSamples.Now, isInbound: false);
        failed.Status = "Failed";
        failed.ReferenceType = "Conversation";
        _api.Chats.Add(ChatSamples.Chat());
        _api.Messages.Add(failed);
        var chats = Create();
        await chats.CheckAsync();
        chats.Open(ChatSamples.Phone);
        var bubble = Assert.Single(chats.Thread.OfType<WhatsAppMessageItemViewModel>());
        Assert.True(bubble.CanRetry);

        await chats.RetryAsync(bubble);

        Assert.Contains("api/communications/messages/9/retry", _api.Calls);
    }

    private WhatsAppChatsViewModel Create() => new(_api, (kind, id) => _opened.Add((kind, id)), () => ChatSamples.Now);
}
