using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Proves a webhook call came from YCloud. Header form: <c>t=UNIX_SECONDS,s=HEX</c>, where the
/// signature is HMAC-SHA256 over the timestamp, a period and the exact request body.
/// </summary>
public static class YCloudSignatureVerifier
{
    public const string HeaderName = "YCloud-Signature";
    private const int SignatureHexLength = 64;
    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public static bool IsValid(ReadOnlySpan<byte> body, string? header, string? secret, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(header) || string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        string? timestamp = null;
        var signatures = new List<string>();
        foreach (var part in header.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.StartsWith("t=", StringComparison.Ordinal))
            {
                if (timestamp != null)
                {
                    return false;
                }

                timestamp = part[2..];
            }
            else if (part.StartsWith("s=", StringComparison.Ordinal))
            {
                signatures.Add(part[2..]);
            }
        }

        if (!long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || Math.Abs((decimal)now.ToUnixTimeSeconds() - seconds) > (decimal)Tolerance.TotalSeconds)
        {
            return false;
        }

        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret));
        hmac.AppendData(Encoding.ASCII.GetBytes(timestamp + "."));
        hmac.AppendData(body);
        var expected = hmac.GetHashAndReset();

        foreach (var signature in signatures)
        {
            if (signature.Length == SignatureHexLength
                && signature.All(char.IsAsciiHexDigit)
                && CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature)))
            {
                return true;
            }
        }

        return false;
    }
}
