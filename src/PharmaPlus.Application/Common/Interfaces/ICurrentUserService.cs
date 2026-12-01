namespace PharmaPlus.Application.Common.Interfaces;

/// <summary>
/// Provides identity information about the currently authenticated user.
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    string? IpAddress { get; }
    IReadOnlyCollection<string> Permissions { get; }
    bool IsAuthenticated { get; }
}

