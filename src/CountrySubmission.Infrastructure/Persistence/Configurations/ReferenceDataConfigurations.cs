using CountrySubmission.Domain.Countries;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Recipients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Infrastructure.Persistence.Configurations;

internal sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.HasKey(c => c.Code);
        builder.Property(c => c.Code).HasMaxLength(Country.CodeLength);
        builder.Property(c => c.Name).HasMaxLength(Country.MaxNameLength);

        builder.HasData(SeedData.Countries);
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.UserName).HasMaxLength(User.MaxUserNameLength);
        builder.Property(u => u.DisplayName).HasMaxLength(User.MaxDisplayNameLength);
        builder.HasIndex(u => u.UserName).IsUnique();

        builder.HasData(SeedData.Users);
    }
}

internal sealed class CountryMembershipConfiguration : IEntityTypeConfiguration<CountryMembership>
{
    public void Configure(EntityTypeBuilder<CountryMembership> builder)
    {
        builder.HasKey(m => new { m.UserId, m.CountryCode });
        builder.Property(m => m.CountryCode).HasMaxLength(Country.CodeLength);
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<User>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Country>().WithMany().HasForeignKey(m => m.CountryCode).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.CountryCode, m.Role });

        builder.HasData(SeedData.Memberships);
    }
}

internal sealed class RecipientConfiguration : IEntityTypeConfiguration<Recipient>
{
    public void Configure(EntityTypeBuilder<Recipient> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.CountryCode).HasMaxLength(Country.CodeLength);
        builder.Property(r => r.Name).HasMaxLength(Recipient.MaxNameLength);
        builder.Property(r => r.Organization).HasMaxLength(Recipient.MaxOrganizationLength);

        builder.HasOne<Country>().WithMany().HasForeignKey(r => r.CountryCode).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(SeedData.Recipients);
    }
}
