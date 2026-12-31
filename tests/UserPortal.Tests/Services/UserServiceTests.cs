using UserPortal.Tests.Helpers;
using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class UserServiceTests
{
    private readonly TestData data = new();
    private readonly UserService service;

    public UserServiceTests()
    {
        service = data.CreateUserService();
    }

    [Fact]
    public async Task GetUsersAsync_ReturnsCopies_SoChangesAreNotSaved()
    {
        IReadOnlyList<User> users = await service.GetUsersAsync();
        users[0].FullName = "Changed in memory";

        IReadOnlyList<User> reloaded = await service.GetUsersAsync();
        Assert.DoesNotContain(reloaded, u => u.FullName == "Changed in memory");
    }

    [Fact]
    public async Task CreateAsync_WithValidInput_SavesTrimmedActiveUserWithHashedPassword()
    {
        UserInput input = TestData.NewUserInput(username: "  jdoe ", fullName: " John Doe ", email: " john@example.com ");

        OperationResult result = await service.CreateAsync(input);

        Assert.True(result.Succeeded);
        User created = await data.GetUserAsync("jdoe");
        Assert.Equal("John Doe", created.FullName);
        Assert.Equal("john@example.com", created.Email);
        Assert.True(created.IsActive);
        Assert.Equal(FixedTimeProvider.DefaultNow.UtcDateTime, created.CreatedAtUtc);
        Assert.True(data.Hasher.Verify(TestData.ValidPassword, created.PasswordHash, created.PasswordSalt));
    }

    [Fact]
    public async Task CreateAsync_WithInvalidProfile_ReturnsError()
    {
        OperationResult result = await service.CreateAsync(TestData.NewUserInput(email: "bad"));

        Assert.False(result.Succeeded);
        Assert.Equal("Enter a valid email address.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WithWeakPassword_ReturnsError()
    {
        OperationResult result = await service.CreateAsync(TestData.NewUserInput(password: "weak"));

        Assert.False(result.Succeeded);
        Assert.Equal("Password must be at least 8 characters.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WithExistingUsername_IgnoringCase_ReturnsError()
    {
        OperationResult result = await service.CreateAsync(TestData.NewUserInput(username: "ADMIN"));

        Assert.False(result.Succeeded);
        Assert.Equal("Username 'ADMIN' is already taken.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WithExistingEmail_ReturnsError()
    {
        OperationResult result = await service.CreateAsync(TestData.NewUserInput(email: "ADMIN@userportal.local"));

        Assert.False(result.Succeeded);
        Assert.Equal("Email 'ADMIN@userportal.local' is already used by another user.", result.Error);
    }

    [Fact]
    public async Task CreateAsync_WithNull_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!));
    }

    [Fact]
    public async Task UpdateAsync_WithValidInput_SavesChangesAndKeepsPassword()
    {
        User user = await data.GetUserAsync("user");
        UserInput input = UserInput.FromUser(user);
        input.FullName = "Updated Name";
        input.Email = "updated@example.com";

        OperationResult result = await service.UpdateAsync(user.Id, input);

        Assert.True(result.Succeeded);
        User updated = await data.GetUserAsync("user");
        Assert.Equal("Updated Name", updated.FullName);
        Assert.Equal("updated@example.com", updated.Email);
        Assert.Equal(user.PasswordHash, updated.PasswordHash);
    }

    [Fact]
    public async Task UpdateAsync_WithNewPassword_ChangesPassword()
    {
        User user = await data.GetUserAsync("user");
        UserInput input = UserInput.FromUser(user);
        input.Password = "NewPassw0rd";

        OperationResult result = await service.UpdateAsync(user.Id, input);

        Assert.True(result.Succeeded);
        User updated = await data.GetUserAsync("user");
        Assert.True(data.Hasher.Verify("NewPassw0rd", updated.PasswordHash, updated.PasswordSalt));
    }

    [Fact]
    public async Task UpdateAsync_WithWeakNewPassword_ReturnsError()
    {
        User user = await data.GetUserAsync("user");
        UserInput input = UserInput.FromUser(user);
        input.Password = "short";

        OperationResult result = await service.UpdateAsync(user.Id, input);

        Assert.False(result.Succeeded);
        Assert.Equal("Password must be at least 8 characters.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidProfile_ReturnsError()
    {
        User user = await data.GetUserAsync("user");
        UserInput input = UserInput.FromUser(user);
        input.FullName = string.Empty;

        OperationResult result = await service.UpdateAsync(user.Id, input);

        Assert.False(result.Succeeded);
        Assert.Equal("Full name is required.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_ForUnknownUser_ReturnsNotFound()
    {
        OperationResult result = await service.UpdateAsync(Guid.NewGuid(), TestData.NewUserInput());

        Assert.False(result.Succeeded);
        Assert.Equal(UserService.NotFoundError, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_ToUsernameOfAnotherUser_ReturnsError()
    {
        User user = await data.GetUserAsync("user");
        UserInput input = UserInput.FromUser(user);
        input.Username = "admin";

        OperationResult result = await service.UpdateAsync(user.Id, input);

        Assert.False(result.Succeeded);
        Assert.Equal("Username 'admin' is already taken.", result.Error);
    }

    [Fact]
    public async Task UpdateAsync_KeepingOwnUsername_Succeeds()
    {
        User admin = await data.GetUserAsync("admin");

        OperationResult result = await service.UpdateAsync(admin.Id, UserInput.FromUser(admin));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_RemovingAdminRoleFromLastAdmin_ReturnsError()
    {
        User admin = await data.GetUserAsync("admin");
        UserInput input = UserInput.FromUser(admin);
        input.Role = UserRole.User;

        OperationResult result = await service.UpdateAsync(admin.Id, input);

        Assert.False(result.Succeeded);
        Assert.Equal(UserService.LastAdminError, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_RemovingAdminRoleWhenAnotherAdminExists_Succeeds()
    {
        await service.CreateAsync(TestData.NewUserInput(username: "admin2", email: "admin2@example.com", role: UserRole.Admin));
        User admin = await data.GetUserAsync("admin");
        UserInput input = UserInput.FromUser(admin);
        input.Role = UserRole.User;

        OperationResult result = await service.UpdateAsync(admin.Id, input);

        Assert.True(result.Succeeded);
        Assert.Equal(UserRole.User, (await data.GetUserAsync("admin")).Role);
    }

    [Fact]
    public async Task UpdateAsync_WithNull_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateAsync(Guid.NewGuid(), null!));
    }

    [Fact]
    public async Task SetActiveAsync_DeactivateNormalUser_Succeeds()
    {
        User admin = await data.GetUserAsync("admin");
        User user = await data.GetUserAsync("user");

        OperationResult result = await service.SetActiveAsync(user.Id, false, admin.Id);

        Assert.True(result.Succeeded);
        Assert.False((await data.GetUserAsync("user")).IsActive);
    }

    [Fact]
    public async Task SetActiveAsync_ReactivateUser_Succeeds()
    {
        User user = await data.GetUserAsync("user");
        await service.SetActiveAsync(user.Id, false, null);

        OperationResult result = await service.SetActiveAsync(user.Id, true, null);

        Assert.True(result.Succeeded);
        Assert.True((await data.GetUserAsync("user")).IsActive);
    }

    [Fact]
    public async Task SetActiveAsync_WhenAlreadyInRequestedState_SucceedsWithoutChange()
    {
        User user = await data.GetUserAsync("user");

        OperationResult result = await service.SetActiveAsync(user.Id, true, null);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task SetActiveAsync_DeactivateSelf_ReturnsError()
    {
        await service.CreateAsync(TestData.NewUserInput(username: "admin2", email: "admin2@example.com", role: UserRole.Admin));
        User admin = await data.GetUserAsync("admin");

        OperationResult result = await service.SetActiveAsync(admin.Id, false, admin.Id);

        Assert.False(result.Succeeded);
        Assert.Equal("You cannot deactivate your own account.", result.Error);
    }

    [Fact]
    public async Task SetActiveAsync_DeactivateLastAdmin_ReturnsError()
    {
        User admin = await data.GetUserAsync("admin");

        OperationResult result = await service.SetActiveAsync(admin.Id, false, currentUserId: null);

        Assert.False(result.Succeeded);
        Assert.Equal(UserService.LastAdminError, result.Error);
    }

    [Fact]
    public async Task SetActiveAsync_ForUnknownUser_ReturnsNotFound()
    {
        OperationResult result = await service.SetActiveAsync(Guid.NewGuid(), false, null);

        Assert.Equal(UserService.NotFoundError, result.Error);
    }

    [Fact]
    public async Task DeleteAsync_NormalUser_RemovesIt()
    {
        User admin = await data.GetUserAsync("admin");
        User user = await data.GetUserAsync("user");

        OperationResult result = await service.DeleteAsync(user.Id, admin.Id);

        Assert.True(result.Succeeded);
        Assert.DoesNotContain(await service.GetUsersAsync(), u => u.Username == "user");
    }

    [Fact]
    public async Task DeleteAsync_Self_ReturnsError()
    {
        User admin = await data.GetUserAsync("admin");

        OperationResult result = await service.DeleteAsync(admin.Id, admin.Id);

        Assert.False(result.Succeeded);
        Assert.Equal("You cannot delete your own account.", result.Error);
    }

    [Fact]
    public async Task DeleteAsync_LastAdmin_ReturnsError()
    {
        User admin = await data.GetUserAsync("admin");

        OperationResult result = await service.DeleteAsync(admin.Id, currentUserId: null);

        Assert.Equal(UserService.LastAdminError, result.Error);
    }

    [Fact]
    public async Task DeleteAsync_ForUnknownUser_ReturnsNotFound()
    {
        OperationResult result = await service.DeleteAsync(Guid.NewGuid(), null);

        Assert.Equal(UserService.NotFoundError, result.Error);
    }
}
