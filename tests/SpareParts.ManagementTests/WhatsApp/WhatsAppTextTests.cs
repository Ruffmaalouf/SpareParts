using SpareParts.Desktop.Wpf.ViewModels;
using Xunit;

namespace SpareParts.ManagementTests.WhatsApp;

public sealed class WhatsAppTextTests
{
    [Theory]
    [InlineData("+9613884219", "+961 3 884 219")]
    [InlineData("+96171000245", "+961 71 000 245")]
    [InlineData("+491701234567", "+491701234567")]
    [InlineData(null, "")]
    public void Lebanese_numbers_are_spaced_and_others_stay_as_they_are(string? phone, string expected)
        => Assert.Equal(expected, WhatsAppText.FormatPhone(phone));

    [Theory]
    [InlineData("Rami Haddad", "RH")]
    [InlineData("Nassar", "NA")]
    [InlineData("محمد شحادة", "مش")]
    [InlineData("+961 70 000 112", null)]
    [InlineData("", null)]
    public void Initials_come_from_names_only(string name, string? expected)
        => Assert.Equal(expected, WhatsAppText.Initials(name));

    [Theory]
    [InlineData("[Photo]", "camera", "Photo")]
    [InlineData("[Photo] One of mine is cracked", "camera", "One of mine is cracked")]
    [InlineData("[Voice note]", "mic", "Voice note")]
    [InlineData("Is it [Photo] quality?", null, "Is it [Photo] quality?")]
    public void Stored_labels_become_an_icon_in_the_list(string body, string? icon, string text)
        => Assert.Equal(new WhatsAppPreview(icon, text), WhatsAppText.Preview(body));

    [Theory]
    [InlineData("بدي الأولى", true)]
    [InlineData("480$ تمام", true)]
    [InlineData("Hello محمد", false)]
    [InlineData("123", false)]
    public void Lines_that_start_in_arabic_run_from_the_right(string text, bool expected)
        => Assert.Equal(expected, WhatsAppText.IsRightToLeft(text));

    [Theory]
    [InlineData("Could not reach this number on WhatsApp.", "could not reach this number on WhatsApp")]
    [InlineData("WhatsApp refused it.", "WhatsApp refused it")]
    [InlineData("", "WhatsApp did not take it")]
    public void Failure_reasons_follow_the_words_not_sent(string message, string expected)
        => Assert.Equal(expected, WhatsAppText.FailureReason(message));

    [Theory]
    [InlineData(0, "Today", "15:00")]
    [InlineData(1, "Yesterday", "Yesterday")]
    [InlineData(3, "Sun 13 December", "Sunday")]
    [InlineData(10, "Sun 6 December", "6 Dec")]
    public void Days_are_named_the_way_people_say_them(int daysAgo, string dayLine, string listTime)
    {
        var time = ChatSamples.Now.AddDays(-daysAgo);

        Assert.Equal(dayLine, WhatsAppText.DayLabel(time, ChatSamples.Now));
        Assert.Equal(listTime, WhatsAppText.ListTime(time, ChatSamples.Now));
    }
}
