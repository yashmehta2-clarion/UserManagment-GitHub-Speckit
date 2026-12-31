using UserPortal.Tests.Helpers;
using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class LocalStorageUserRepositoryTests
{
    private readonly TestData data = new();

    [Fact]
    public async Task GetAllAsync_WhenStorageIsEmpty_SeedsAdminAndUserAndSavesThem()
    {
        IReadOnlyList<User> users = await data.Repository.GetAllAsync();

        Assert.Equal(2, users.Count);
        Assert.Contains(users, u => u.Username == "admin" && u.Role == UserRole.Admin && u.IsActive);
        Assert.Contains(users, u => u.Username == "user" && u.Role == UserRole.User && u.IsActive);
        Assert.All(users, u => Assert.Equal(FixedTimeProvider.DefaultNow.UtcDateTime, u.CreatedAtUtc));
        Assert.True(data.Storage.Items.ContainsKey(LocalStorageUserRepository.StorageKey));
    }

    [Fact]
    public async Task SeededUsers_HaveHashedPasswords_ThatVerify()
    {
        IReadOnlyList<User> users = await data.Repository.GetAllAsync();
        User admin = users.Single(u => u.Username == "admin");

        Assert.DoesNotContain("Admin@123", data.Storage.Items[LocalStorageUserRepository.StorageKey]);
        Assert.True(data.Hasher.Verify("Admin@123", admin.PasswordHash, admin.PasswordSalt));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("   ")]
    public async Task GetAllAsync_WithCorruptOrEmptyData_ReSeeds(string stored)
    {
        data.Storage.Items[LocalStorageUserRepository.StorageKey] = stored;

        IReadOnlyList<User> users = await data.Repository.GetAllAsync();

        Assert.Equal(2, users.Count);
    }

    [Fact]
    public async Task SaveAllAsync_ThenGetAllAsync_ReturnsSavedUsers()
    {
        var user = new User { Username = "saved", FullName = "Saved User", Email = "saved@example.com", Role = UserRole.Admin };

        await data.Repository.SaveAllAsync([user]);
        IReadOnlyList<User> users = await data.Repository.GetAllAsync();

        User loaded = Assert.Single(users);
        Assert.Equal(user.Id, loaded.Id);
        Assert.Equal(UserRole.Admin, loaded.Role);
    }

    [Fact]
    public async Task SaveAllAsync_StoresRoleAsText()
    {
        await data.Repository.SaveAllAsync([new User { Username = "x", Role = UserRole.Admin }]);

        Assert.Contains("\"Role\":\"Admin\"", data.Storage.Items[LocalStorageUserRepository.StorageKey]);
    }

    [Fact]
    public async Task SaveAllAsync_WithNull_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => data.Repository.SaveAllAsync(null!));
    }
}
