namespace UserPortal.Web.Models;

/// <summary>
/// Values entered in the add-user form or the inline edit row.
/// </summary>
public sealed class UserInput
{
    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Required when creating a user; optional when editing (blank keeps the current password).
    /// </summary>
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    /// <summary>
    /// Creates an edit model pre-filled from an existing user. The password stays blank.
    /// </summary>
    /// <param name="user">The user being edited.</param>
    /// <returns>A new input object.</returns>
    public static UserInput FromUser(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return new UserInput
        {
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role
        };
    }
}
