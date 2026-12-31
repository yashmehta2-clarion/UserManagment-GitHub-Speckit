using UserPortal.Tests.Helpers;
using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class AuthServiceTests
{
    private readonly TestData data = new();
    private readonly AuthService auth;
    private int changedCount;

    public AuthServiceTests()
    {
        auth = data.CreateAuthService();
        auth.AuthenticationChanged += () => changedCount++;
    }

    [Fact]
    public async Task LoginAsync_AsAdmin_SignsInAndStoresSession()
    {
        OperationResult result = await auth.LoginAsync("admin", "Admin@123", UserRole.Admin);

        Assert.True(result.Succeeded);
        Assert.True(auth.IsAuthenticated);
        Assert.True(auth.IsAdmin);
        Assert.Equal(auth.CurrentUser!.Id.ToString(), data.Storage.Items[AuthService.SessionKey]);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public async Task LoginAsync_AsNormalUser_SignsInWithoutAdminRights()
    {
        OperationResult result = await auth.LoginAsync("user", "User@123", UserRole.User);

        Assert.True(result.Succeeded);
        Assert.True(auth.IsAuthenticated);
        Assert.False(auth.IsAdmin);
    }

    [Fact]
    public async Task LoginAsync_TrimsAndIgnoresCaseOfUsername()
    {
        OperationResult result = await auth.LoginAsync("  ADMIN ", "Admin@123", UserRole.Admin);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("", "Admin@123")]
    [InlineData("admin", "")]
    [InlineData("   ", "x")]
    public async Task LoginAsync_WithMissingValues_ReturnsError(string username, string password)
    {
        OperationResult result = await auth.LoginAsync(username, password, UserRole.Admin);

        Assert.Equal("Enter your username and password.", result.Error);
        Assert.False(auth.IsAuthenticated);
    }

    [Theory]
    [InlineData("admin", "wrong")]
    [InlineData("nobody", "Admin@123")]
    public async Task LoginAsync_WithWrongCredentials_ReturnsError(string username, string password)
    {
        OperationResult result = await auth.LoginAsync(username, password, UserRole.Admin);

        Assert.Equal(AuthService.InvalidCredentialsError, result.Error);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public async Task LoginAsync_WithInactiveAccount_ReturnsError()
    {
        UserService users = data.CreateUserService();
        User user = await data.GetUserAsync("user");
        await users.SetActiveAsync(user.Id, false, null);

        OperationResult result = await auth.LoginAsync("user", "User@123", UserRole.User);

        Assert.Equal("This account is inactive. Please contact an administrator.", result.Error);
    }

    [Fact]
    public async Task LoginAsync_NormalUserChoosingAdmin_ReturnsError()
    {
        OperationResult result = await auth.LoginAsync("user", "User@123", UserRole.Admin);

        Assert.Equal("This account does not have administrator access. Choose Normal user.", result.Error);
    }

    [Fact]
    public async Task LoginAsync_AdminChoosingNormalUser_ReturnsError()
    {
        OperationResult result = await auth.LoginAsync("admin", "Admin@123", UserRole.User);

        Assert.Equal("This is an administrator account. Choose Admin to sign in.", result.Error);
    }

    [Fact]
    public async Task LogoutAsync_ClearsUserAndSession()
    {
        await auth.LoginAsync("admin", "Admin@123", UserRole.Admin);

        await auth.LogoutAsync();

        Assert.False(auth.IsAuthenticated);
        Assert.False(data.Storage.Items.ContainsKey(AuthService.SessionKey));
        Assert.Equal(2, changedCount);
    }

    [Fact]
    public async Task InitializeAsync_WithStoredSession_RestoresUser()
    {
        await auth.LoginAsync("user", "User@123", UserRole.User);
        AuthService freshTab = data.CreateAuthService();

        await freshTab.InitializeAsync();

        Assert.Equal("user", freshTab.CurrentUser?.Username);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    public async Task InitializeAsync_WithoutValidSession_StaysSignedOut(string? sessionValue)
    {
        if (sessionValue is not null)
        {
            data.Storage.Items[AuthService.SessionKey] = sessionValue;
        }

        await auth.InitializeAsync();

        Assert.False(auth.IsAuthenticated);
    }

    [Fact]
    public async Task InitializeAsync_ForDeletedUser_ClearsSession()
    {
        data.Storage.Items[AuthService.SessionKey] = Guid.NewGuid().ToString();

        await auth.InitializeAsync();

        Assert.False(auth.IsAuthenticated);
        Assert.False(data.Storage.Items.ContainsKey(AuthService.SessionKey));
    }

    [Fact]
    public async Task RefreshAsync_WhenUserWasDeactivated_SignsOut()
    {
        await auth.LoginAsync("user", "User@123", UserRole.User);
        await data.CreateUserService().SetActiveAsync(auth.CurrentUser!.Id, false, null);

        await auth.RefreshAsync();

        Assert.False(auth.IsAuthenticated);
    }

    [Fact]
    public async Task RefreshAsync_LoadsLatestProfile()
    {
        await auth.LoginAsync("admin", "Admin@123", UserRole.Admin);
        UserInput input = UserInput.FromUser(auth.CurrentUser!);
        input.FullName = "Renamed Admin";
        await data.CreateUserService().UpdateAsync(auth.CurrentUser!.Id, input);

        await auth.RefreshAsync();

        Assert.Equal("Renamed Admin", auth.CurrentUser!.FullName);
    }

    [Fact]
    public async Task RefreshAsync_WhenSignedOut_DoesNothing()
    {
        await auth.RefreshAsync();

        Assert.False(auth.IsAuthenticated);
        Assert.Equal(0, changedCount);
    }
}
