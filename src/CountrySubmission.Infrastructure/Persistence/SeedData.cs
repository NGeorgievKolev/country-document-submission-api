using CountrySubmission.Domain.Countries;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Recipients;

namespace CountrySubmission.Infrastructure.Persistence;

public static class SeedData
{
    public const string Northland = "NRL";
    public const string Southmere = "SMR";

    public static readonly Guid NorthlandEditor1Id = Guid.Parse("a1000000-0000-0000-0000-000000000001");
    public static readonly Guid NorthlandEditor2Id = Guid.Parse("a1000000-0000-0000-0000-000000000002");
    public static readonly Guid NorthlandReviewer1Id = Guid.Parse("a1000000-0000-0000-0000-000000000003");
    public static readonly Guid NorthlandReviewer2Id = Guid.Parse("a1000000-0000-0000-0000-000000000004");
    public static readonly Guid SouthmereEditorId = Guid.Parse("a1000000-0000-0000-0000-000000000005");
    public static readonly Guid SouthmereReviewerId = Guid.Parse("a1000000-0000-0000-0000-000000000006");
    public static readonly Guid DualRoleUserId = Guid.Parse("a1000000-0000-0000-0000-000000000007");
    public static readonly Guid NoAccessUserId = Guid.Parse("a1000000-0000-0000-0000-000000000008");

    public static readonly Guid NorthlandFinanceRecipientId = Guid.Parse("b1000000-0000-0000-0000-000000000001");
    public static readonly Guid NorthlandPlanningRecipientId = Guid.Parse("b1000000-0000-0000-0000-000000000002");
    public static readonly Guid SouthmereFinanceRecipientId = Guid.Parse("b1000000-0000-0000-0000-000000000003");
    public static readonly Guid SouthmereHealthRecipientId = Guid.Parse("b1000000-0000-0000-0000-000000000004");

    public static IReadOnlyList<Country> Countries =>
    [
        new(Northland, "Republic of Northland"),
        new(Southmere, "Southmere Federation"),
    ];

    public static IReadOnlyList<User> Users =>
    [
        new(NorthlandEditor1Id, "north.editor1", "Northland Editor One"),
        new(NorthlandEditor2Id, "north.editor2", "Northland Editor Two"),
        new(NorthlandReviewer1Id, "north.reviewer1", "Northland Reviewer One"),
        new(NorthlandReviewer2Id, "north.reviewer2", "Northland Reviewer Two"),
        new(SouthmereEditorId, "south.editor", "Southmere Editor"),
        new(SouthmereReviewerId, "south.reviewer", "Southmere Reviewer"),
        new(DualRoleUserId, "dual.role", "Dual Role User"),
        new(NoAccessUserId, "no.access", "User Without Country Access"),
    ];

    public static IReadOnlyList<CountryMembership> Memberships =>
    [
        new(NorthlandEditor1Id, Northland, CountryRole.Editor),
        new(NorthlandEditor2Id, Northland, CountryRole.Editor),
        new(NorthlandReviewer1Id, Northland, CountryRole.Reviewer),
        new(NorthlandReviewer2Id, Northland, CountryRole.Reviewer),
        new(SouthmereEditorId, Southmere, CountryRole.Editor),
        new(SouthmereReviewerId, Southmere, CountryRole.Reviewer),
        new(DualRoleUserId, Southmere, CountryRole.Editor),
        new(DualRoleUserId, Northland, CountryRole.Reviewer),
    ];

    public static IReadOnlyList<Recipient> Recipients =>
    [
        new(NorthlandFinanceRecipientId, Northland, "Budget Directorate", "Northland Ministry of Finance"),
        new(NorthlandPlanningRecipientId, Northland, "Strategy Unit", "Northland National Planning Office"),
        new(SouthmereFinanceRecipientId, Southmere, "Treasury Division", "Southmere Ministry of Finance"),
        new(SouthmereHealthRecipientId, Southmere, "Programme Office", "Southmere Ministry of Health"),
    ];
}
