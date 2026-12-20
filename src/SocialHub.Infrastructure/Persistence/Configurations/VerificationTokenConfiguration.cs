using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialHub.Domain.Identity;

namespace SocialHub.Infrastructure.Persistence.Configurations;

public sealed class VerificationTokenConfiguration : IEntityTypeConfiguration<VerificationToken>
{
    public void Configure(EntityTypeBuilder<VerificationToken> entity)
    {
        entity.ToTable("verification_tokens", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_token_hash_length",
                $"LENGTH(token_hash) = {VerificationTokenConstraints.TokenHashLength}");
            tableBuilder.HasCheckConstraint(
                "CK_email_length",
                $"LENGTH(email) BETWEEN {VerificationTokenConstraints.EmailMinLength} AND {VerificationTokenConstraints.EmailMaxLength}");
            tableBuilder.HasCheckConstraint(
                "chk_purpose_states",
                "purpose IN ('email_verification', 'password_reset')");
        });

        entity.HasKey(v => v.Id);

        entity.Property(v => v.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        entity.Property(v => v.UserId)
            .HasColumnName("user_id")
            .IsRequired()
            .HasColumnType("uuid");

        entity.HasIndex(v => v.UserId)
            .HasDatabaseName(VerificationTokenConstraints.DatabaseUserId);

        entity.Property(v => v.TokenHash)
            .HasColumnName("token_hash")
            .IsRequired()
            .HasColumnType("text");

        entity.HasIndex(v => v.TokenHash)
            .IsUnique()
            .HasDatabaseName(VerificationTokenConstraints.DatabaseTokenHash);

        entity.Property(v => v.Purpose)
            .HasColumnName("purpose")
            .IsRequired()
            .HasColumnType("text");

        entity.Property(v => v.Email)
            .HasColumnName("email")
            .IsRequired()
            .HasColumnType("citext");

        entity.HasIndex(v => v.Email)
            .HasDatabaseName(VerificationTokenConstraints.DatabaseEmail);

        entity.Property(v => v.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired()
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql("now()")
            .HasColumnType("timestamptz");

        entity.Property(v => v.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired()
            .HasColumnType("timestamptz");
        
        entity.Property(v => v.UsedAt)
            .HasColumnName("used_at")
            .HasColumnType("timestamptz");
        
        entity.HasIndex(v => new { v.UserId, v.Purpose })
            .HasDatabaseName("idx_verification_user_purpose_active")
            .HasFilter("used_at IS NULL");

        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_verification_tokens_user");
    }
}
