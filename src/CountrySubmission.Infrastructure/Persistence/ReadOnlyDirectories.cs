using CountrySubmission.Application.Persistence;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Recipients;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Infrastructure.Persistence;

public sealed class UserDirectory(CountrySubmissionDbContext dbContext) : IUserDirectory
{
    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<User?> FindByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        var normalizedUserName = userName.Trim().ToLowerInvariant();
        return dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.UserName == normalizedUserName, cancellationToken);
    }

    public async Task<IReadOnlyList<CountryMembership>> GetMembershipsAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.CountryMemberships.AsNoTracking().Where(m => m.UserId == userId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<User>> GetUsersInRoleAsync(
        string countryCode,
        CountryRole role,
        CancellationToken cancellationToken) =>
        await dbContext.Users.AsNoTracking()
            .Where(u => dbContext.CountryMemberships.Any(m => m.UserId == u.Id && m.CountryCode == countryCode && m.Role == role))
            .OrderBy(u => u.DisplayName)
            .ToListAsync(cancellationToken);
}

public sealed class RecipientDirectory(CountrySubmissionDbContext dbContext) : IRecipientDirectory
{
    public Task<Recipient?> FindAsync(Guid recipientId, CancellationToken cancellationToken) =>
        dbContext.Recipients.AsNoTracking().SingleOrDefaultAsync(r => r.Id == recipientId, cancellationToken);

    public async Task<IReadOnlyList<Recipient>> GetByCountryAsync(string countryCode, CancellationToken cancellationToken) =>
        await dbContext.Recipients.AsNoTracking()
            .Where(r => r.CountryCode == countryCode)
            .OrderBy(r => r.Organization)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);
}

public sealed class DocumentContentReader(CountrySubmissionDbContext dbContext) : IDocumentContentReader
{
    public Task<byte[]?> GetContentAsync(Guid contentId, CancellationToken cancellationToken) =>
        dbContext.DocumentContents.AsNoTracking()
            .Where(c => c.Id == contentId)
            .Select(c => c.Data)
            .SingleOrDefaultAsync(cancellationToken);
}
