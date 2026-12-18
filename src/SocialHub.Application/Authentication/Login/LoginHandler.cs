using Microsoft.Extensions.Logging;
using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Abstractions.Security;
using SocialHub.Application.Authentication.Common;
using SocialHub.Domain.Identity;

namespace SocialHub.Application.Authentication.Login;

public sealed class LoginHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDummyHashProvider _dummyHashProvider;
    private readonly ILogger<LoginHandler> _logger;

    public LoginHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IDummyHashProvider dummyHashProvider,
        ILogger<LoginHandler> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _dummyHashProvider = dummyHashProvider;
        _logger = logger;
    }

    public async Task<LoginResult> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        string normalisedIdentifier = command.Identifier.Trim();
        bool isEmail = normalisedIdentifier.Contains('@');
        if (isEmail)
            normalisedIdentifier = normalisedIdentifier.ToLowerInvariant();

        User? user = isEmail
            ? await _userRepository.FindByEmailAsync(normalisedIdentifier, cancellationToken)
            : await _userRepository.FindByUsernameAsync(normalisedIdentifier, cancellationToken);

        string hashToCheck = user?.PasswordHash ?? _dummyHashProvider.DummyHash;
        bool passwordValid = _passwordHasher.Verify(command.Password, hashToCheck);

        if (user is null || !passwordValid)
            return LoginResult.InvalidCredentials();

        if (_passwordHasher.NeedsRehash(user.PasswordHash))
        {
            string upgradedHash = _passwordHasher.Hash(command.Password);
            bool saved = await _userRepository.TryUpdatePasswordHashAsync(user, upgradedHash, cancellationToken);

            if (!saved)
                _logger.LogWarning("Password rehash could not be saved for user {UserId}.", user.Id);
        }

        var authenticatedUser = new AuthenticatedUser(user.Id, user.Username, user.Email);
        return LoginResult.Success(authenticatedUser);
    }
}
