using Bunit;
using UserPortal.Tests.Helpers;
using UserPortal.Web.Pages;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Components;

public class LoginTests : ComponentTestBase
{
    private IRenderedComponent<Login> RenderLogin() => Render<Login>();

    private static void EnterCredentials(IRenderedComponent<Login> cut, string username, string password)
    {
        cut.Find("[data-test=username]").SetInput(username);
        cut.Find("[data-test=password]").SetInput(password);
    }

    [Fact]
    public void Renders_WithNormalUserSelectedByDefault()
    {
        IRenderedComponent<Login> cut = RenderLogin();

        Assert.Contains("active", cut.Find("[data-test=as-user]").ClassList);
        Assert.DoesNotContain("active", cut.Find("[data-test=as-admin]").ClassList);
        Assert.Equal("Sign in", cut.Find("[data-test=sign-in]").TextContent.Trim());
    }

    [Fact]
    public void SelectingAdmin_ChangesTheSignInButton()
    {
        IRenderedComponent<Login> cut = RenderLogin();

        cut.Find("[data-test=as-admin]").Click();

        Assert.Contains("active", cut.Find("[data-test=as-admin]").ClassList);
        Assert.Equal("Sign in as Admin", cut.Find("[data-test=sign-in]").TextContent.Trim());
    }

    [Fact]
    public void NormalUser_WithValidCredentials_GoesToDashboard()
    {
        IRenderedComponent<Login> cut = RenderLogin();
        EnterCredentials(cut, "user", "User@123");

        cut.Find("form").Submit();

        Assert.EndsWith("/home", Navigation.Uri);
        Assert.True(Auth.IsAuthenticated);
    }

    [Fact]
    public void Admin_WithValidCredentials_GoesToUserManagement()
    {
        IRenderedComponent<Login> cut = RenderLogin();
        cut.Find("[data-test=as-admin]").Click();
        EnterCredentials(cut, "admin", "Admin@123");

        cut.Find("form").Submit();

        Assert.EndsWith("/admin/users", Navigation.Uri);
        Assert.True(Auth.IsAdmin);
    }

    [Fact]
    public void WrongPassword_ShowsErrorAndClearsPassword()
    {
        IRenderedComponent<Login> cut = RenderLogin();
        EnterCredentials(cut, "user", "wrong");

        cut.Find("form").Submit();

        Assert.Equal(AuthService.InvalidCredentialsError, cut.Find("[data-test=login-error]").TextContent);
        Assert.Equal(string.Empty, cut.Find("[data-test=password]").GetAttribute("value") ?? string.Empty);
        Assert.False(Auth.IsAuthenticated);
    }

    [Fact]
    public void WrongAccountType_ShowsError()
    {
        IRenderedComponent<Login> cut = RenderLogin();
        cut.Find("[data-test=as-admin]").Click();
        EnterCredentials(cut, "user", "User@123");

        cut.Find("form").Submit();

        Assert.Contains("does not have administrator access", cut.Find("[data-test=login-error]").TextContent);
    }

    [Fact]
    public void SwitchingAccountType_ClearsError()
    {
        IRenderedComponent<Login> cut = RenderLogin();
        cut.Find("form").Submit();
        Assert.NotEmpty(cut.FindAll("[data-test=login-error]"));

        cut.Find("[data-test=as-admin]").Click();

        Assert.Empty(cut.FindAll("[data-test=login-error]"));
    }

    [Fact]
    public void TogglePassword_SwitchesBetweenHiddenAndVisible()
    {
        IRenderedComponent<Login> cut = RenderLogin();
        Assert.Equal("password", cut.Find("[data-test=password]").GetAttribute("type"));

        cut.Find("[data-test=toggle-password]").Click();
        Assert.Equal("text", cut.Find("[data-test=password]").GetAttribute("type"));
        Assert.Equal("Hide", cut.Find("[data-test=toggle-password]").TextContent.Trim());

        cut.Find("[data-test=toggle-password]").Click();
        Assert.Equal("password", cut.Find("[data-test=password]").GetAttribute("type"));
    }

    [Fact]
    public async Task WhenAlreadySignedInAsAdmin_RedirectsToUserManagement()
    {
        await SignInAsAdminAsync();

        RenderLogin();

        Assert.EndsWith("/admin/users", Navigation.Uri);
    }

    [Fact]
    public async Task WhenAlreadySignedInAsUser_RedirectsToDashboard()
    {
        await SignInAsUserAsync();

        RenderLogin();

        Assert.EndsWith("/home", Navigation.Uri);
    }
}
