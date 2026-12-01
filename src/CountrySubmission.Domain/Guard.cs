using CountrySubmission.Domain.Exceptions;

namespace CountrySubmission.Domain;

internal static class Guard
{
    public static string RequiredText(string? value, int maxLength, string fieldName)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainValidationException($"{fieldName} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainValidationException($"{fieldName} must not exceed {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? OptionalText(string? value, int maxLength, string fieldName) =>
        string.IsNullOrWhiteSpace(value) ? null : RequiredText(value, maxLength, fieldName);

    public static Guid RequiredId(Guid value, string paramName) =>
        value == Guid.Empty ? throw new ArgumentException("Identifier must not be empty.", paramName) : value;

    public static DateTime Utc(DateTime value, string paramName) =>
        value.Kind == DateTimeKind.Utc ? value : throw new ArgumentException("Timestamp must be in UTC.", paramName);
}
