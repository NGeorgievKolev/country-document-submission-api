namespace CountrySubmission.Domain.Exceptions;

public sealed class ReviewerNotAssignedException()
    : Exception("Only the reviewer assigned to the submission can make a review decision.");
