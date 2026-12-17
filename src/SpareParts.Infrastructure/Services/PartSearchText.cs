namespace SpareParts.Infrastructure.Services;

/// <summary>Turns what the user typed into upper-case words and a compact number ("31100-PLM A02" finds 31100PLMA02).</summary>
internal sealed class PartSearchText
{
    public const int MaxWords = 6;
    private const int MinNumberLength = 4;

    private PartSearchText(string text, IReadOnlyList<string> words, string? number)
    {
        Text = text;
        Words = words;
        Number = number;
    }

    public string Text { get; }
    public IReadOnlyList<string> Words { get; }
    public string? Number { get; }

    public static PartSearchText Parse(string? value)
    {
        var words = (value ?? string.Empty)
            .ToUpperInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var text = string.Join(' ', words);
        var compact = new string(text.Where(char.IsLetterOrDigit).ToArray());
        var isNumber = compact.Length >= MinNumberLength && compact.Any(char.IsDigit);

        return new PartSearchText(text, words.Distinct().Take(MaxWords).ToArray(), isNumber ? compact : null);
    }
}
