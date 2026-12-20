using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SocialHub.Domain.Identity;

namespace SocialHub.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> entity)
    {
        entity.ToTable("refresh_tokens", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_tokenhash_length",
                $"LENGTH(token_hash) = {RefreshTokenConstraints.TokenHashLength}");
        });

        entity.HasKey(r => r.Id);

        entity.Property(r => r.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        entity.Property(r => r.UserId)
            .HasColumnName("user_id")
            .IsRequired()
            .HasColumnType("uuid");

        entity.HasIndex(r => r.UserId)
            .HasDatabaseName(RefreshTokenConstraints.DatabaseUserId);

        entity.Property(r => r.TokenHash)
            .HasColumnName("token_hash")
            .IsRequired()
            .HasColumnType("text");

        entity.HasIndex(r => r.TokenHash)
            .IsUnique()
            .HasDatabaseName(RefreshTokenConstraints.DatabaseTokenHash);

        entity.Property(r => r.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()")
            .HasColumnType("timestamptz")
            .ValueGeneratedOnAdd();

        entity.Property(r => r.SessionStartedAt)
            .HasColumnName("session_started_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        entity.Property(r => r.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired()
            .HasColumnType("timestamptz");

        entity.Property(r => r.RevokedAt)
            .HasColumnName("revoked_at")
            .HasColumnType("timestamptz");

        entity.Property(r => r.ReplacedById)
            .HasColumnName("replaced_by_id")
            .HasColumnType("uuid");

        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_refresh_user_id");

        entity.HasOne<RefreshToken>()
            .WithMany()
            .HasForeignKey(r => r.ReplacedById)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_replaced_by_id");
    }
}
