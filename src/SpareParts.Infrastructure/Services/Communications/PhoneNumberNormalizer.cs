namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Turns the many ways a phone number gets typed into one stored form. WhatsApp always reports
/// full international numbers, while staff usually type the local form ("03 884 219").
/// </summary>
public static class PhoneNumberNormalizer
{
    private const int MaxInternationalDigits = 15;
    private const int MaxLocalDigits = 8;
    private const int MinLocalDigits = 7;

    /// <summary>
    /// Returns "+" and digits when the country is known, bare digits when it is not, and an empty
    /// string when the value cannot be one phone number.
    /// </summary>
    public static string Normalize(string? phone, string? defaultCountryCode)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var isInternational = phone.TrimStart().StartsWith('+');
        var digits = DigitsOnly(phone);
        if (digits.Length == 0)
        {
            return string.Empty;
        }

        if (!isInternational && digits.StartsWith("00", StringComparison.Ordinal))
        {
            digits = digits[2..];
            isInternational = true;
        }

        var countryCode = DigitsOnly(defaultCountryCode ?? string.Empty);
        if (countryCode.Length > 0)
        {
            if (!isInternational)
            {
                if (digits[0] == '0')
                {
                    digits = countryCode + digits[1..];
                    isInternational = true;
                }
                else if (digits.Length is >= MinLocalDigits and <= MaxLocalDigits)
                {
                    digits = countryCode + digits;
                    isInternational = true;
                }
                else if (digits.Length > MaxLocalDigits)
                {
                    // Longer than any local number, so the country code is already there.
                    isInternational = true;
                }
            }

            // "+961 03 884 219": the local leading zero is not dialled after the country code.
            if (digits.StartsWith(countryCode + "0", StringComparison.Ordinal))
            {
                digits = countryCode + digits[(countryCode.Length + 1)..];
            }
        }

        if (digits.Length is 0 or > MaxInternationalDigits)
        {
            return string.Empty;
        }

        return isInternational ? "+" + digits : digits;
    }

    /// <summary>For numbers reported by WhatsApp, which always carry the country code.</summary>
    public static string FromInternational(string? phone)
    {
        var digits = DigitsOnly(phone ?? string.Empty);
        return digits.Length is 0 or > MaxInternationalDigits ? string.Empty : "+" + digits;
    }

    public static string DigitsOnly(string value)
        => new(value.Where(char.IsAsciiDigit).ToArray());
}
