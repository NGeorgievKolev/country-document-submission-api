namespace CountrySubmission.Domain.Submissions;

public enum AuditAction
{
    Created = 1,
    DocumentUploaded = 2,
    ReviewerAssigned = 3,
    SubmittedForReview = 4,
    Approved = 5,
    ReturnedForRevision = 6,
    DistributionCompleted = 7,
}
