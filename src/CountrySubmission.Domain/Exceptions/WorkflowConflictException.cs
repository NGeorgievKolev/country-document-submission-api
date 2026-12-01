namespace CountrySubmission.Domain.Exceptions;

public sealed class WorkflowConflictException(string message) : Exception(message);
