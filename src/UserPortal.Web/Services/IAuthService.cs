using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Sign-in state for the current browser tab, persisted in localStorage.
/// </summary>
public interface IAuthService
{
    event Action? AuthenticationChanged;

    User? CurrentUser { get; }

    bool IsAuthenticated { get; }

    bool IsAdmin { get; }

    Task InitializeAsync();

    Task<OperationResult> LoginAsync(string username, string password, UserRole loginAs);

    Task LogoutAsync();

    Task RefreshAsync();
}
