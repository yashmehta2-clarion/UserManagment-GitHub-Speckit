using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Checks credentials, enforces the selected account type and keeps the session in localStorage.
/// </summary>
public sealed class AuthService(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    IBrowserStorage storage) : IAuthService
{
    public const string SessionKey = "userportal.session";
    public const string InvalidCredentialsError = "Invalid username or password.";

    public event Action? AuthenticationChanged;

    public User? CurrentUser { get; private set; }

    public bool IsAuthenticated => CurrentUser is not null;

    public bool IsAdmin => CurrentUser?.Role == UserRole.Admin;

    public async Task InitializeAsync()
    {
        string? sessionValue = await storage.GetItemAsync(SessionKey);
        if (!Guid.TryParse(sessionValue, out Guid userId))
        {
            CurrentUser = null;
            return;
        }

        await LoadCurrentUserAsync(userId);
    }

    public async Task<OperationResult> LoginAsync(string username, string password, UserRole loginAs)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return OperationResult.Failure("Enter your username and password.");
        }

        IReadOnlyList<User> users = await repository.GetAllAsync();
        User? user = users.FirstOrDefault(
            u => string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));

        if (user is null || !passwordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
        {
            return OperationResult.Failure(InvalidCredentialsError);
        }

        if (!user.IsActive)
        {
            return OperationResult.Failure("This account is inactive. Please contact an administrator.");
        }

        if (user.Role != loginAs)
        {
            return OperationResult.Failure(loginAs == UserRole.Admin
                ? "This account does not have administrator access. Choose Normal user."
                : "This is an administrator account. Choose Admin to sign in.");
        }

        CurrentUser = user.Clone();
        await storage.SetItemAsync(SessionKey, user.Id.ToString());
        AuthenticationChanged?.Invoke();
        return OperationResult.Success();
    }

    public async Task LogoutAsync()
    {
        CurrentUser = null;
        await storage.RemoveItemAsync(SessionKey);
        AuthenticationChanged?.Invoke();
    }

    public async Task RefreshAsync()
    {
        if (CurrentUser is null)
        {
            return;
        }

        await LoadCurrentUserAsync(CurrentUser.Id);
    }

    private async Task LoadCurrentUserAsync(Guid userId)
    {
        IReadOnlyList<User> users = await repository.GetAllAsync();
        User? user = users.FirstOrDefault(u => u.Id == userId);

        if (user is null || !user.IsActive)
        {
            CurrentUser = null;
            await storage.RemoveItemAsync(SessionKey);
        }
        else
        {
            CurrentUser = user.Clone();
        }

        AuthenticationChanged?.Invoke();
    }
}
