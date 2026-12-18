using Microsoft.EntityFrameworkCore;
using Npgsql;
using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Authentication.Common;
using SocialHub.Application.Users.Common;
using SocialHub.Domain.Identity;
using SocialHub.Infrastructure.Persistence;

namespace SocialHub.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db) => _db = db;

    public Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default)
        => _db.Users.AnyAsync(u => u.Username == normalizedUsername, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => _db.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<User?> FindByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default)
    => _db.Users.FirstOrDefaultAsync(u => u.Username == normalizedUsername, cancellationToken);

    public Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    => _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    // Register
    public async Task<UserWriteOutcome> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return UserWriteOutcome.Success;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            if (pg.ConstraintName == UserConstraints.DatabaseEmail)
                return UserWriteOutcome.DuplicateEmail;

            if (pg.ConstraintName == UserConstraints.DatabaseUsername)
                return UserWriteOutcome.DuplicateUsername;

            throw;
        }
    }

    // Login
    public async Task<bool> TryUpdatePasswordHashAsync(
    User user,
    string newPasswordHash,
    CancellationToken cancellationToken = default)
    {
        user.PasswordHash = newPasswordHash;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    public Task<UserProfile?> GetProfileByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    => _db.Users
        .AsNoTracking()
        .Where(u => u.Id == userId)
        .Select(u => new UserProfile(u.Id, u.Username, u.Email, u.CreatedAt))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<AuthenticatedUser?> FindAuthenticatedUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new AuthenticatedUser(u.Id, u.Username, u.Email))
            .FirstOrDefaultAsync(cancellationToken);

}