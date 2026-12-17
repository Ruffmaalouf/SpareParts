using SpareParts.Infrastructure.Data;
using SpareParts.Infrastructure.Data.Repositories;

namespace SpareParts.Infrastructure.Services;

/// <summary>Matches a phone number to a saved customer or supplier.</summary>
internal static class MessageContactResolver
{
    private const int ComparableTailLength = 7;

    public static ResolvedRecipient Resolve(DbSession session, string normalizedPhone, string? fallbackName)
    {
        var customer = new CustomersRepository(session)
            .GetAll()
            .FirstOrDefault(item => PhoneMatches(item.Phone, normalizedPhone));
        if (customer != null)
        {
            return new ResolvedRecipient("Customer", customer.Id, customer.Name, customer.Phone);
        }

        var supplier = new SuppliersRepository(session)
            .GetAll()
            .FirstOrDefault(item => PhoneMatches(item.Phone, normalizedPhone));
        if (supplier != null)
        {
            return new ResolvedRecipient("Supplier", supplier.Id, supplier.Name, supplier.Phone);
        }

        var name = string.IsNullOrWhiteSpace(fallbackName) ? normalizedPhone : fallbackName.Trim();
        return new ResolvedRecipient("Manual", null, name, normalizedPhone);
    }

    private static bool PhoneMatches(string? candidatePhone, string normalizedPhone)
    {
        var candidateDigits = PhoneNumberNormalizer.DigitsOnly(candidatePhone ?? string.Empty);
        var phoneDigits = PhoneNumberNormalizer.DigitsOnly(normalizedPhone);
        if (candidateDigits.Length == 0)
        {
            return false;
        }

        if (string.Equals(candidateDigits, phoneDigits, StringComparison.Ordinal))
        {
            return true;
        }

        return candidateDigits.Length >= ComparableTailLength
            && phoneDigits.Length >= ComparableTailLength
            && string.Equals(
                candidateDigits[^ComparableTailLength..],
                phoneDigits[^ComparableTailLength..],
                StringComparison.Ordinal);
    }
}
