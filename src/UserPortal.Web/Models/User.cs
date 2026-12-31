namespace UserPortal.Web.Models;

/// <summary>
/// A user account stored in the browser's localStorage.
/// </summary>
public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    public bool IsActive { get; set; } = true;

    public string PasswordHash { get; set; } = string.Empty;

    public string PasswordSalt { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Returns a copy, so callers cannot change stored data by accident.
    /// </summary>
    /// <returns>A shallow copy of this user.</returns>
    public User Clone() => (User)MemberwiseClone();
}
