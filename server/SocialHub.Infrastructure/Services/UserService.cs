using SocialHub.Infrastructure.Data;
using SocialHub.Core.Results;
using SocialHub.Core.Abstractions;
using Microsoft.EntityFrameworkCore;


namespace SocialHub.Infrastructure.Services;

public sealed class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext dbContext)
    {
        _db = dbContext;
    }

    public async Task<UserProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserProfile(u.Id, u.Username, u.Email, u.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

            return user;
    }


}

