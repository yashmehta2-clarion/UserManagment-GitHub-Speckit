using Bunit;
using Microsoft.AspNetCore.Components;
using UserPortal.Tests.Helpers;
using UserPortal.Web.Layout;
using UserPortal.Web.Models;

namespace UserPortal.Tests.Components;

public class LayoutTests : ComponentTestBase
{
    private IRenderedComponent<MainLayout> RenderMainLayout() =>
        Render<MainLayout>(parameters => parameters
            .Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "Page body"))));

    [Fact]
    public void MainLayout_WhenSignedOut_RedirectsToLogin()
    {
        IRenderedComponent<MainLayout> cut = RenderMainLayout();

        Assert.EndsWith("/login", Navigation.Uri);
        Assert.DoesNotContain("Page body", cut.Markup);
    }

    [Fact]
    public async Task MainLayout_ForAdmin_ShowsUsersLinkNameAndBody()
    {
        await SignInAsAdminAsync();

        IRenderedComponent<MainLayout> cut = RenderMainLayout();

        Assert.Equal("System Administrator", cut.Find("[data-test=current-user]").TextContent);
        Assert.NotEmpty(cut.FindAll("[data-test=nav-users]"));
        Assert.Contains("Page body", cut.Markup);
    }

    [Fact]
    public async Task MainLayout_ForNormalUser_HidesUsersLink()
    {
        await SignInAsUserAsync();

        IRenderedComponent<MainLayout> cut = RenderMainLayout();

        Assert.Empty(cut.FindAll("[data-test=nav-users]"));
    }

    [Fact]
    public async Task SignOut_ClearsSessionAndRedirectsToLogin()
    {
        await SignInAsAdminAsync();
        IRenderedComponent<MainLayout> cut = RenderMainLayout();

        cut.Find("[data-test=logout]").Click();

        cut.WaitForAssertion(() => Assert.EndsWith("/login", Navigation.Uri));
        Assert.False(Auth.IsAuthenticated);
        Assert.False(Storage.Items.ContainsKey(UserPortal.Web.Services.AuthService.SessionKey));
    }

    [Fact]
    public async Task ProfileChange_UpdatesHeaderAfterRefresh()
    {
        await SignInAsAdminAsync();
        IRenderedComponent<MainLayout> cut = RenderMainLayout();
        UserInput input = UserInput.FromUser(Auth.CurrentUser!);
        input.FullName = "Renamed Admin";
        await Users.UpdateAsync(Auth.CurrentUser!.Id, input);

        await Auth.RefreshAsync();

        cut.WaitForAssertion(() => Assert.Equal("Renamed Admin", cut.Find("[data-test=current-user]").TextContent));
    }

    [Fact]
    public async Task MainLayout_AfterDispose_StopsListeningToSignInChanges()
    {
        await SignInAsAdminAsync();
        RenderMainLayout();

        await DisposeComponentsAsync();
        await Auth.LogoutAsync();

        Assert.DoesNotContain("/login", Navigation.Uri);
    }

    [Fact]
    public void LoginLayout_RendersBodyInsideLoginShell()
    {
        IRenderedComponent<LoginLayout> cut = Render<LoginLayout>(parameters => parameters
            .Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "Login body"))));

        Assert.Contains("Login body", cut.Find(".login-shell").TextContent);
    }
}
