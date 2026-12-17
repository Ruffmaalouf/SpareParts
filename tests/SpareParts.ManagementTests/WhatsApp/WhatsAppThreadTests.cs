using SpareParts.Desktop.Wpf.ViewModels;
using Xunit;

namespace SpareParts.ManagementTests.WhatsApp;

public sealed class WhatsAppThreadTests
{
    [Fact]
    public void Photos_sent_together_share_a_bubble_of_at_most_four()
    {
        var messages = Enumerable.Range(1, 5)
            .Select(id => ChatSamples.Message(id, ChatSamples.Now.AddSeconds(id), body: "[Photo]", media: "image"));

        var bubbles = WhatsAppThread.Arrange(messages, ChatSamples.Now).Where(part => part.Day == null).ToList();

        Assert.Equal([4, 1], bubbles.Select(bubble => bubble.Messages.Count));
    }

    [Fact]
    public void A_photo_with_its_own_words_or_sent_later_or_failed_stands_alone()
    {
        var first = ChatSamples.Message(1, ChatSamples.Now.AddMinutes(-20), body: "[Photo]", media: "image");
        var withWords = ChatSamples.Message(2, ChatSamples.Now.AddMinutes(-20), body: "[Photo] This one", media: "image");
        var later = ChatSamples.Message(3, ChatSamples.Now.AddMinutes(-10), body: "[Photo]", media: "image");
        var failed = ChatSamples.Message(4, ChatSamples.Now.AddMinutes(-10), body: "[Photo]", media: "image");
        failed.Status = "Failed";

        var bubbles = WhatsAppThread.Arrange([first, withWords, later, failed], ChatSamples.Now).Where(part => part.Day == null);

        Assert.All(bubbles, bubble => Assert.Single(bubble.Messages));
    }

    [Fact]
    public void A_day_line_stands_before_the_first_message_of_each_day()
    {
        var parts = WhatsAppThread.Arrange(
            [
                ChatSamples.Message(1, ChatSamples.Now.AddDays(-1)),
                ChatSamples.Message(2, ChatSamples.Now),
                ChatSamples.Message(3, ChatSamples.Now)
            ],
            ChatSamples.Now);

        Assert.Equal(["Yesterday", null, "Today", null, null], parts.Select(part => part.Day));
    }
}
