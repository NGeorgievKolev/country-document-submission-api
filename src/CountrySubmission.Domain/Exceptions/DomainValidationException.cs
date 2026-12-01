namespace CountrySubmission.Domain.Exceptions;

public sealed class DomainValidationException(string message) : Exception(message);
