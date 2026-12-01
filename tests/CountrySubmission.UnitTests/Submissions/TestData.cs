using System.Security.Cryptography;
using System.Text;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.UnitTests.Submissions;

internal static class TestData
{
    public const string CountryCode = "NRL";
    public const string Title = "Country Partnership Framework 2027";

    public static readonly Guid EditorId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid SecondEditorId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid ReviewerId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid OtherReviewerId = Guid.Parse("20000000-0000-0000-0000-000000000002");
    public static readonly Guid RecipientId = Guid.Parse("30000000-0000-0000-0000-000000000001");
    public static readonly Guid UnknownSnapshotId = Guid.Parse("50000000-0000-0000-0000-000000000001");

    private static readonly DateTime s_start = new(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    public static DateTime At(int minute) => s_start.AddMinutes(minute);

    public static DocumentFile Document(int number, string fileName = "partnership-framework.pdf") =>
        new(
            Guid.Parse($"40000000-0000-0000-0000-{number:D12}"),
            fileName,
            "application/pdf",
            1024 * number,
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"content-{number}"))));

    public static Submission Draft() => Submission.Create(CountryCode, Title, EditorId, At(0));

    public static Submission ReadyForReview()
    {
        var submission = Draft();
        submission.UploadDocument(Document(1), EditorId, At(1));
        submission.AssignReviewer(ReviewerId, EditorId, At(2));
        return submission;
    }

    public static Submission InReview()
    {
        var submission = ReadyForReview();
        submission.SubmitForReview(EditorId, At(3));
        return submission;
    }

    public static Submission Returned()
    {
        var submission = InReview();
        submission.ReturnForRevision(submission.LatestSnapshot!.Id, ReviewerId, "Please update the budget table.", At(4));
        return submission;
    }

    public static Submission Approved()
    {
        var submission = InReview();
        submission.Approve(submission.LatestSnapshot!.Id, ReviewerId, null, At(4));
        return submission;
    }

    public static Submission Distributed()
    {
        var submission = Approved();
        submission.CompleteDistribution(RecipientId, EditorId, At(5));
        return submission;
    }

    public static Submission InState(SubmissionStatus status) => status switch
    {
        SubmissionStatus.Draft => ReadyForReview(),
        SubmissionStatus.InReview => InReview(),
        SubmissionStatus.Returned => Returned(),
        SubmissionStatus.Approved => Approved(),
        SubmissionStatus.Distributed => Distributed(),
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
