namespace SocialHub.Application.Authentication.Common;

public enum RotationStatus { Rotated, Unknown, Expired, ReuseDetected }

public sealed class RotationResult
{
    public RotationStatus Status { get; }
    public IssuedRefreshToken? Token { get; }
    public AuthenticatedUser? User { get; }
    public bool IsSuccess => Status == RotationStatus.Rotated;

    private RotationResult(RotationStatus status, IssuedRefreshToken? token = null, AuthenticatedUser? user = null)
    {
        Token = token;
        Status = status;
        User = user;
    }
    public static RotationResult Rotated(IssuedRefreshToken token, AuthenticatedUser user) => new(RotationStatus.Rotated, token, user);

    public static RotationResult Unknown() => new(RotationStatus.Unknown);

    public static RotationResult Expired() => new(RotationStatus.Expired);

    public static RotationResult ReuseDetected() => new(RotationStatus.ReuseDetected);
}