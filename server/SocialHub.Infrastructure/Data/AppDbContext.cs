using Microsoft.EntityFrameworkCore;
using SocialHub.Core.Entities;
using SocialHub.Core.Constants;

namespace SocialHub.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Import citext type
        modelBuilder.HasPostgresExtension("citext");

        modelBuilder.Entity<User>(entity =>
        {
            // Table name / Primary Key
            entity.ToTable("users", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint("CK_username_length", $"LENGTH(username) BETWEEN {UserConstraints.UsernameMinLength} AND {UserConstraints.UsernameMaxLength}");
                tableBuilder.HasCheckConstraint("CK_email_length", $"LENGTH(email) BETWEEN {UserConstraints.EmailMinLength} AND {UserConstraints.EmailMaxLength}");
            }
            );

            entity.HasKey(u => u.Id);

            // Id
            entity.Property(u => u.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()");

            // Username
            entity.Property(u => u.Username)
                .HasColumnName("username")
                .IsRequired()
                .HasColumnType("citext");

            entity.HasIndex(u => u.Username)
                .IsUnique()
                .HasDatabaseName(UserConstraints.DatabaseUsername);

            // Email
            entity.Property(u => u.Email)
                .HasColumnName("email")
                .IsRequired()
                .HasColumnType("citext");

            entity.HasIndex(u => u.Email)
                .IsUnique()
                .HasDatabaseName(UserConstraints.DatabaseEmail);

            // Password
            entity.Property(u => u.PasswordHash)
                .HasColumnName("password_hash")
                .IsRequired()
                .HasColumnType("text");

            // CreatedAt
            entity.Property(u => u.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired()
                .ValueGeneratedOnAdd()
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamptz");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            // Table name / Primary Key
            entity.ToTable("refresh_tokens", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_tokenhash_length",
                    $"LENGTH(token_hash) = {RefreshTokenConstraints.TokenHashLength}");
            }
            );

            entity.HasKey(r => r.Id);

            // Id
            entity.Property(r => r.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()");

            // UserId
            entity.Property(r => r.UserId)
                .HasColumnName("user_id")
                .IsRequired()
                .HasColumnType("uuid");

            entity.HasIndex(r => r.UserId)
                .HasDatabaseName(RefreshTokenConstraints.DatabaseUserId);

            // TokenHash
            entity.Property(r => r.TokenHash)
                .HasColumnName("token_hash")
                .IsRequired()
                .HasColumnType("text");

            entity.HasIndex(r => r.TokenHash)
                .IsUnique()
                .HasDatabaseName(RefreshTokenConstraints.DatabaseTokenHash);

            // CreatedAt
            entity.Property(r => r.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamptz")
                .ValueGeneratedOnAdd();

            // SessionStartedAt
            entity.Property(r => r.SessionStartedAt)
                .HasColumnName("session_started_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            // ExpiresAt
            entity.Property(r => r.ExpiresAt)
                .HasColumnName("expires_at")
                .IsRequired()
                .HasColumnType("timestamptz");

            // RevokedAt
            entity.Property(r => r.RevokedAt)
                .HasColumnName("revoked_at")
                .HasColumnType("timestamptz");

            // ReplacedById
            entity.Property(r => r.ReplacedById)
                .HasColumnName("replaced_by_id")
                .HasColumnType("uuid");

            // Foreign key: Users (id) -> Refresh token 
            modelBuilder.Entity<RefreshToken>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_user_id");

            // Foreign key: Refresh token (replacedbyid) -> Refresh token 
            modelBuilder.Entity<RefreshToken>()
                .HasOne<RefreshToken>()
                .WithMany()
                .HasForeignKey(r => r.ReplacedById)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_replaced_by_id");
        });

    }

}