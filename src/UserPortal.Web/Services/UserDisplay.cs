using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Small formatting helpers used by several pages.
/// </summary>
public static class UserDisplay
{
    public static string Initials(string? fullName)
    {
        string[] parts = (fullName ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => string.Concat(parts[0][..1], parts[^1][..1]).ToUpperInvariant()
        };
    }

    public static string RoleLabel(UserRole role) => role == UserRole.Admin ? "Admin" : "Normal user";

    public static string RoleCss(UserRole role) => role == UserRole.Admin ? "badge-admin" : "badge-user";

    public static string FormatDate(DateTime utc) => utc.ToLocalTime().ToString("dd MMM yyyy");
}
