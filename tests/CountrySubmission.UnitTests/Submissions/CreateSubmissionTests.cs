using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class CreateSubmissionTests
{
    [Fact]
    public void Create_StartsInDraftWithCreatedAuditEntry()
    {
        var submission = Submission.Create(" nrl ", "  " + Title + "  ", EditorId, At(0));

        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        Assert.Equal(CountryCode, submission.CountryCode);
        Assert.Equal(Title, submission.Title);
        Assert.Equal(EditorId, submission.CreatedBy);
        Assert.Equal(At(0), submission.CreatedAtUtc);
        Assert.Null(submission.WorkingDocument);
        Assert.Null(submission.AssignedReviewerId);
        Assert.Empty(submission.Snapshots);
        Assert.Equal(1, submission.Version);

        var entry = Assert.Single(submission.AuditEntries);
        Assert.Equal(AuditAction.Created, entry.Action);
        Assert.Equal(EditorId, entry.ActorId);
        Assert.Equal(At(0), entry.OccurredAtUtc);
        Assert.Null(entry.FromStatus);
        Assert.Equal(SubmissionStatus.Draft, entry.ToStatus);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutTitle_IsRejected(string title)
    {
        Assert.Throws<DomainValidationException>(() => Submission.Create(CountryCode, title, EditorId, At(0)));
    }

    [Fact]
    public void Create_WithTooLongTitle_IsRejected()
    {
        var title = new string('a', Submission.MaxTitleLength + 1);

        Assert.Throws<DomainValidationException>(() => Submission.Create(CountryCode, title, EditorId, At(0)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("NR")]
    [InlineData("NORTH")]
    [InlineData("N1L")]
    public void Create_WithInvalidCountryCode_IsRejected(string countryCode)
    {
        Assert.Throws<DomainValidationException>(() => Submission.Create(countryCode, Title, EditorId, At(0)));
    }

    [Fact]
    public void Create_WithNonUtcTimestamp_IsRejected()
    {
        var localTime = DateTime.SpecifyKind(At(0), DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => Submission.Create(CountryCode, Title, EditorId, localTime));
    }
}
