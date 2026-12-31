using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Validates and applies create, update, activate/deactivate and delete operations,
/// then saves the full list back to localStorage.
/// </summary>
public sealed class UserService(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider) : IUserService
{
    public const string NotFoundError = "User not found. It may have been deleted.";
    public const string LastAdminError = "At least one active administrator is required.";

    public async Task<IReadOnlyList<User>> GetUsersAsync()
    {
        IReadOnlyList<User> users = await repository.GetAllAsync();
        return users.Select(user => user.Clone()).ToList();
    }

    public async Task<OperationResult> CreateAsync(UserInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        string? error = UserValidator.ValidateProfile(input) ?? UserValidator.ValidatePassword(input.Password);
        if (error is not null)
        {
            return OperationResult.Failure(error);
        }

        List<User> users = [.. await repository.GetAllAsync()];
        error = FindDuplicate(users, input, excludeId: null);
        if (error is not null)
        {
            return OperationResult.Failure(error);
        }

        (string hash, string salt) = passwordHasher.Hash(input.Password);
        users.Add(new User
        {
            Username = input.Username.Trim(),
            FullName = input.FullName.Trim(),
            Email = input.Email.Trim(),
            Role = input.Role,
            IsActive = true,
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        });

        await repository.SaveAllAsync(users);
        return OperationResult.Success();
    }

    public async Task<OperationResult> UpdateAsync(Guid id, UserInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        string? error = UserValidator.ValidateProfile(input);
        if (error is null && !string.IsNullOrEmpty(input.Password))
        {
            error = UserValidator.ValidatePassword(input.Password);
        }

        if (error is not null)
        {
            return OperationResult.Failure(error);
        }

        List<User> users = [.. await repository.GetAllAsync()];
        User? user = users.FirstOrDefault(u => u.Id == id);
        if (user is null)
        {
            return OperationResult.Failure(NotFoundError);
        }

        error = FindDuplicate(users, input, excludeId: id);
        if (error is not null)
        {
            return OperationResult.Failure(error);
        }

        if (input.Role != UserRole.Admin && IsLastActiveAdmin(users, user))
        {
            return OperationResult.Failure(LastAdminError);
        }

        ApplyChanges(user, input);
        await repository.SaveAllAsync(users);
        return OperationResult.Success();
    }

    public async Task<OperationResult> SetActiveAsync(Guid id, bool isActive, Guid? currentUserId)
    {
        List<User> users = [.. await repository.GetAllAsync()];
        User? user = users.FirstOrDefault(u => u.Id == id);
        if (user is null)
        {
            return OperationResult.Failure(NotFoundError);
        }

        if (user.IsActive == isActive)
        {
            return OperationResult.Success();
        }

        if (!isActive && id == currentUserId)
        {
            return OperationResult.Failure("You cannot deactivate your own account.");
        }

        if (!isActive && IsLastActiveAdmin(users, user))
        {
            return OperationResult.Failure(LastAdminError);
        }

        user.IsActive = isActive;
        await repository.SaveAllAsync(users);
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteAsync(Guid id, Guid? currentUserId)
    {
        List<User> users = [.. await repository.GetAllAsync()];
        User? user = users.FirstOrDefault(u => u.Id == id);
        if (user is null)
        {
            return OperationResult.Failure(NotFoundError);
        }

        if (id == currentUserId)
        {
            return OperationResult.Failure("You cannot delete your own account.");
        }

        if (IsLastActiveAdmin(users, user))
        {
            return OperationResult.Failure(LastAdminError);
        }

        users.Remove(user);
        await repository.SaveAllAsync(users);
        return OperationResult.Success();
    }

    private static string? FindDuplicate(IEnumerable<User> users, UserInput input, Guid? excludeId)
    {
        string username = input.Username.Trim();
        string email = input.Email.Trim();
        List<User> others = users.Where(u => u.Id != excludeId).ToList();

        if (others.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)))
        {
            return $"Username '{username}' is already taken.";
        }

        bool emailTaken = others.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
        return emailTaken ? $"Email '{email}' is already used by another user." : null;
    }

    private static bool IsLastActiveAdmin(IEnumerable<User> users, User user) =>
        user.Role == UserRole.Admin
        && user.IsActive
        && users.Count(u => u.Role == UserRole.Admin && u.IsActive) == 1;

    private void ApplyChanges(User user, UserInput input)
    {
        user.Username = input.Username.Trim();
        user.FullName = input.FullName.Trim();
        user.Email = input.Email.Trim();
        user.Role = input.Role;

        if (!string.IsNullOrEmpty(input.Password))
        {
            (user.PasswordHash, user.PasswordSalt) = passwordHasher.Hash(input.Password);
        }
    }
}
