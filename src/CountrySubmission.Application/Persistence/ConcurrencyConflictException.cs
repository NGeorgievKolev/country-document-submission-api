namespace CountrySubmission.Application.Persistence;

public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The submission was modified by another operation. Reload it and try again.", innerException);
