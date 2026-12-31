using System.Text.Json;
using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Stores all users as one JSON array under a single localStorage key.
/// Seeds one admin and one normal user the first time the app runs.
/// </summary>
public sealed class LocalStorageUserRepository(
    IBrowserStorage storage,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider) : IUserRepository
{
    public const string StorageKey = "userportal.users";

    public const string DefaultAdminUsername = "admin";
    public const string DefaultAdminPassword = "Admin@123";
    public const string DefaultUserUsername = "user";
    public const string DefaultUserPassword = "User@123";

    public async Task<IReadOnlyList<User>> GetAllAsync()
    {
        string? json = await storage.GetItemAsync(StorageKey);
        List<User>? users = Deserialize(json);

        if (users is null || users.Count == 0)
        {
            users = CreateSeedUsers();
            await SaveAllAsync(users);
        }

        return users;
    }

    public async Task SaveAllAsync(IEnumerable<User> users)
    {
        ArgumentNullException.ThrowIfNull(users);
        await storage.SetItemAsync(StorageKey, JsonSerializer.Serialize(users.ToList(), UserJsonContext.Default.ListUser));
    }

    internal List<User> CreateSeedUsers() =>
    [
        CreateSeedUser(DefaultAdminUsername, "System Administrator", "admin@userportal.local", UserRole.Admin, DefaultAdminPassword),
        CreateSeedUser(DefaultUserUsername, "Normal User", "user@userportal.local", UserRole.User, DefaultUserPassword)
    ];

    private static List<User>? Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(json, UserJsonContext.Default.ListUser);
        }
        catch (JsonException)
        {
            // Corrupt data in localStorage: start again with the default accounts.
            return null;
        }
    }

    private User CreateSeedUser(string username, string fullName, string email, UserRole role, string password)
    {
        (string hash, string salt) = passwordHasher.Hash(password);

        return new User
        {
            Username = username,
            FullName = fullName,
            Email = email,
            Role = role,
            IsActive = true,
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };
    }
}
