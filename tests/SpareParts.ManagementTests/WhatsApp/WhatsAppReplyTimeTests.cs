using SpareParts.Desktop.Wpf.ViewModels;
using Xunit;

namespace SpareParts.ManagementTests.WhatsApp;

public sealed class WhatsAppReplyTimeTests
{
    [Theory]
    [InlineData(2, WhatsAppReplyState.Open, "22:00", "tomorrow 13:00")]
    [InlineData(22, WhatsAppReplyState.Low, "2:00", "today 17:00")]
    [InlineData(24, WhatsAppReplyState.Closed, "0:00", "")]
    public void Clock_runs_for_a_day_after_the_customers_last_message(int hoursAgo, WhatsAppReplyState state, string label, string until)
    {
        var messages = new[]
        {
            ChatSamples.Message(1, ChatSamples.Now.AddHours(-hoursAgo)),
            ChatSamples.Message(2, ChatSamples.Now.AddMinutes(-1), isInbound: false)
        };

        var time = WhatsAppReplyTime.From(messages, ChatSamples.Now);

        Assert.Equal((state, label, until), (time.State, time.Label, time.Until));
    }

    [Fact]
    public void Someone_who_never_wrote_has_no_clock_but_gets_a_warning()
    {
        var time = WhatsAppReplyTime.From([ChatSamples.Message(1, ChatSamples.Now, isInbound: false)], ChatSamples.Now);

        Assert.Equal(WhatsAppReplyState.Never, time.State);
        Assert.Contains("not written to you yet", time.ClosedText);
    }
}
