using SocialHub.Application.Abstractions.Persistence;
using SocialHub.Application.Abstractions.Security;
using SocialHub.Application.Authentication.Common;
using SocialHub.Domain.Identity;

namespace SocialHub.Application.Authentication.Register;


public sealed class RegisterUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterUserHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegistrationResult> HandleAsync(
        RegisterUserCommand command,
        CancellationToken cancellationToken = default)
    {
        string normalisedUsername = command.Username.Trim();
        string normalisedEmail = command.Email.Trim().ToLowerInvariant();

        if (await _userRepository.ExistsByUsernameAsync(normalisedUsername, cancellationToken))
            return RegistrationResult.DuplicateUsername();

        if (await _userRepository.ExistsByEmailAsync(normalisedEmail, cancellationToken))
            return RegistrationResult.DuplicateEmail();

        var user = new User
        {
            Username = normalisedUsername,
            Email = normalisedEmail,
            PasswordHash = _passwordHasher.Hash(command.Password)
        };

        var writeOutcome = await _userRepository.AddAsync(user, cancellationToken);

        return writeOutcome switch
        {
            UserWriteOutcome.DuplicateUsername => RegistrationResult.DuplicateUsername(),
            UserWriteOutcome.DuplicateEmail => RegistrationResult.DuplicateEmail(),
            UserWriteOutcome.Success => RegistrationResult.Success(
                new RegisteredUser(user.Id, user.Username, user.Email, user.CreatedAt)),
            _ => throw new InvalidOperationException($"Unexpected outcome: {writeOutcome}")
        };
    }
}
