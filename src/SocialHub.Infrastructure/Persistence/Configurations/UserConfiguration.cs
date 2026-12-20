using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialHub.Domain.Identity;

namespace SocialHub.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> entity)
    {
        entity.ToTable("users", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_username_length",
                $"LENGTH(username) BETWEEN {UserConstraints.UsernameMinLength} AND {UserConstraints.UsernameMaxLength}");
            tableBuilder.HasCheckConstraint(
                "CK_email_length",
                $"LENGTH(email) BETWEEN {UserConstraints.EmailMinLength} AND {UserConstraints.EmailMaxLength}");
        });

        entity.HasKey(u => u.Id);

        entity.Property(u => u.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        entity.Property(u => u.Username)
            .HasColumnName("username")
            .IsRequired()
            .HasColumnType("citext");

        entity.HasIndex(u => u.Username)
            .IsUnique()
            .HasDatabaseName(UserConstraints.DatabaseUsername);

        entity.Property(u => u.Email)
            .HasColumnName("email")
            .IsRequired()
            .HasColumnType("citext");

        entity.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName(UserConstraints.DatabaseEmail);

        entity.Property(u => u.PasswordHash)
            .HasColumnName("password_hash")
            .IsRequired()
            .HasColumnType("text");

        entity.Property(u => u.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired()
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql("now()")
            .HasColumnType("timestamptz");

        entity.HasIndex(u => u.CreatedAt)
            .HasDatabaseName("idx_users_unverified_created_at")
            .HasFilter("email_verified_at IS NULL");

        entity.Property(u => u.EmailVerifiedAt)
            .HasColumnName("email_verified_at")
            .HasColumnType("timestamptz");
    }
}
