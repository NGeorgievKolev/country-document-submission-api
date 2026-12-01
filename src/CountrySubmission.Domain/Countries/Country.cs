using CountrySubmission.Domain.Exceptions;

namespace CountrySubmission.Domain.Countries;

public sealed class Country
{
    public const int CodeLength = 3;
    public const int MaxNameLength = 100;

    public Country(string code, string name)
    {
        Code = NormalizeCode(code);
        Name = Guard.RequiredText(name, MaxNameLength, "Country name");
    }

    public string Code { get; private set; }
    public string Name { get; private set; }

    public static string NormalizeCode(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant() ?? string.Empty;

        if (normalized.Length != CodeLength || !normalized.All(char.IsAsciiLetterUpper))
        {
            throw new DomainValidationException($"Country code must consist of exactly {CodeLength} letters.");
        }

        return normalized;
    }
}
