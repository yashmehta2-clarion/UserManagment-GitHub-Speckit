using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Helpers;

/// <summary>
/// Builds real services over in-memory storage for service-level tests.
/// </summary>
public sealed class TestData
{
    public const string ValidPassword = "Passw0rd!";

    public InMemoryBrowserStorage Storage { get; } = new();

    public PasswordHasher Hasher { get; } = new();

    public FixedTimeProvider Clock { get; } = new();

    public LocalStorageUserRepository Repository => new(Storage, Hasher, Clock);

    public UserService CreateUserService() => new(Repository, Hasher, Clock);

    public AuthService CreateAuthService() => new(Repository, Hasher, Storage);

    public static UserInput NewUserInput(
        string username = "jdoe",
        string fullName = "John Doe",
        string email = "john.doe@example.com",
        string password = ValidPassword,
        UserRole role = UserRole.User) =>
        new()
        {
            Username = username,
            FullName = fullName,
            Email = email,
            Password = password,
            Role = role
        };

    public async Task<User> GetUserAsync(string username)
    {
        IReadOnlyList<User> users = await Repository.GetAllAsync();
        return users.Single(u => u.Username == username);
    }
}
