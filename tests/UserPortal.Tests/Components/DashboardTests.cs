using Bunit;
using UserPortal.Tests.Helpers;
using UserPortal.Web.Pages;

namespace UserPortal.Tests.Components;

public class DashboardTests : ComponentTestBase
{
    [Fact]
    public async Task Admin_SeesProfileAndManageUsersCard()
    {
        await SignInAsAdminAsync();

        IRenderedComponent<Dashboard> cut = Render<Dashboard>();

        Assert.Equal("Hello, System Administrator", cut.Find("[data-test=welcome]").TextContent);
        Assert.Equal("admin", cut.Find("[data-test=profile-username]").TextContent);
        Assert.NotNull(cut.Find("[data-test=manage-users]"));
        Assert.Empty(cut.FindAll("[data-test=user-card]"));
        Assert.Contains("an administrator", cut.Markup);
    }

    [Fact]
    public async Task NormalUser_SeesProfileWithoutAdminCard()
    {
        await SignInAsUserAsync();

        IRenderedComponent<Dashboard> cut = Render<Dashboard>();

        Assert.Equal("Hello, Normal User", cut.Find("[data-test=welcome]").TextContent);
        Assert.NotNull(cut.Find("[data-test=user-card]"));
        Assert.Empty(cut.FindAll("[data-test=admin-card]"));
        Assert.Contains("a normal user", cut.Markup);
    }

    [Fact]
    public void SignedOut_RendersNothing()
    {
        IRenderedComponent<Dashboard> cut = Render<Dashboard>();

        Assert.Empty(cut.FindAll("[data-test=welcome]"));
    }
}
