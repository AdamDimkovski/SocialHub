using SocialHub.Application.Abstractions.Security;

namespace SocialHub.Infrastructure.Security;

public sealed class DummyHashProvider : IDummyHashProvider
{
    public string DummyHash { get; }

    public DummyHashProvider(IPasswordHasher passwordHasher)
    {
        DummyHash = passwordHasher.Hash(Guid.NewGuid().ToString("N"));
    }
}
