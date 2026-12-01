using CountrySubmission.Domain.Identity;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.IntegrationTests.Persistence;

public sealed class DatabaseInitializationTests : PersistenceTestBase
{
    [Fact]
    public async Task Migrate_AppliesAllMigrationsAndSeedData()
    {
        await using var dbContext = Database.CreateDbContext();

        Assert.Empty(await dbContext.Database.GetPendingMigrationsAsync(CancellationToken));
        Assert.Equal(2, await dbContext.Countries.CountAsync(CancellationToken));
        Assert.Equal(8, await dbContext.Users.CountAsync(CancellationToken));
        Assert.Equal(8, await dbContext.CountryMemberships.CountAsync(CancellationToken));
        Assert.Equal(4, await dbContext.Recipients.CountAsync(CancellationToken));
    }

    [Fact]
    public async Task Migrate_Again_DoesNotDuplicateSeedData()
    {
        await using (var dbContext = Database.CreateDbContext())
        {
            await dbContext.Database.MigrateAsync(CancellationToken);
        }

        await using var verification = Database.CreateDbContext();
        Assert.Equal(8, await verification.Users.CountAsync(CancellationToken));
        Assert.Equal(8, await verification.CountryMemberships.CountAsync(CancellationToken));
        Assert.Equal(4, await verification.Recipients.CountAsync(CancellationToken));
    }

    [Fact]
    public async Task UserDirectory_ResolvesSeededIdentitiesAndCountryRoles()
    {
        await using var dbContext = Database.CreateDbContext();
        var directory = new UserDirectory(dbContext);

        var user = await directory.FindByUserNameAsync(" Dual.Role ", CancellationToken);
        Assert.NotNull(user);
        var memberships = await directory.GetMembershipsAsync(user.Id, CancellationToken);
        var reviewers = await directory.GetUsersInRoleAsync(SeedData.Northland, CountryRole.Reviewer, CancellationToken);

        Assert.Equal(SeedData.DualRoleUserId, user.Id);
        Assert.Equal(
            [(SeedData.Northland, CountryRole.Reviewer), (SeedData.Southmere, CountryRole.Editor)],
            memberships.Select(m => (m.CountryCode, m.Role)).Order());
        Assert.Equal(
            [SeedData.DualRoleUserId, SeedData.NorthlandReviewer1Id, SeedData.NorthlandReviewer2Id],
            reviewers.Select(r => r.Id));
        Assert.Empty(await directory.GetMembershipsAsync(SeedData.NoAccessUserId, CancellationToken));
    }

    [Fact]
    public async Task RecipientDirectory_ReturnsOnlyRecipientsOfTheRequestedCountry()
    {
        await using var dbContext = Database.CreateDbContext();
        var directory = new RecipientDirectory(dbContext);

        var recipients = await directory.GetByCountryAsync(SeedData.Southmere, CancellationToken);

        Assert.Equal(
            [SeedData.SouthmereFinanceRecipientId, SeedData.SouthmereHealthRecipientId],
            recipients.Select(r => r.Id).Order());
        Assert.All(recipients, r => Assert.Equal(SeedData.Southmere, r.CountryCode));
    }
}
