using System.Text.RegularExpressions;

namespace SpareParts.Infrastructure.Services;

/// <summary>Splits the notes of a catalog part into where it sits in the car and what makes it different.</summary>
internal static partial class PartSearchNotes
{
    private const int MaxDetailLength = 60;

    public static (string Place, string Detail) Split(string? notes)
    {
        var match = PositionedPattern().Match(notes ?? string.Empty);
        if (!match.Success)
        {
            match = UnpositionedPattern().Match(notes ?? string.Empty);
        }

        if (!match.Success)
        {
            return (string.Empty, string.Empty);
        }

        var position = match.Groups["position"].Value.Trim();
        var diagram = match.Groups["diagram"].Value.Trim();
        var place = position.Any(char.IsLetterOrDigit) ? $"{diagram} · pos {position}" : diagram;

        var detail = ListedPattern().Replace(match.Groups["rest"].Value, string.Empty);
        detail = BuiltRangePattern().Replace(detail, "$1").Trim(' ', '.', ';');
        if (detail.Length > MaxDetailLength)
        {
            detail = detail[..(MaxDetailLength - 1)].TrimEnd() + "…";
        }

        return (place, detail);
    }

    [GeneratedRegex(@"Manufacturer catalog: (?:.*? > )?(?<diagram>[^>]*?), position (?<position>[^.]*)\.(?<rest>.*)$", RegexOptions.Singleline)]
    private static partial Regex PositionedPattern();

    [GeneratedRegex(@"Manufacturer catalog: (?:.*? > )?(?<diagram>[^>.]*)\.(?<rest>.*)$", RegexOptions.Singleline)]
    private static partial Regex UnpositionedPattern();

    [GeneratedRegex(@"\s*Listed in \d+ places\.")]
    private static partial Regex ListedPattern();

    [GeneratedRegex(@"\bBuilt ((?:from|until) )")]
    private static partial Regex BuiltRangePattern();
}
