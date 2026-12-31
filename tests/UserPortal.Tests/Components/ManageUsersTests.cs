using Bunit;
using UserPortal.Tests.Helpers;
using UserPortal.Web.Models;
using UserPortal.Web.Pages;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Components;

public class ManageUsersTests : ComponentTestBase
{
    private async Task<IRenderedComponent<ManageUsers>> RenderAsAdminAsync()
    {
        await SignInAsAdminAsync();
        return Render<ManageUsers>();
    }

    private static string Message(IRenderedComponent<ManageUsers> cut) =>
        cut.Find("[data-test=message] span").TextContent;

    [Fact]
    public void SignedOut_ShowsAccessDenied()
    {
        IRenderedComponent<ManageUsers> cut = Render<ManageUsers>();

        Assert.NotNull(cut.Find("[data-test=access-denied]"));
    }

    [Fact]
    public async Task NormalUser_ShowsAccessDenied()
    {
        await SignInAsUserAsync();

        IRenderedComponent<ManageUsers> cut = Render<ManageUsers>();

        Assert.NotNull(cut.Find("[data-test=access-denied]"));
        Assert.Empty(cut.FindAll("table"));
    }

    [Fact]
    public async Task Admin_SeesGridWithSeededUsersAndStats()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        Assert.NotNull(cut.Find("[data-test=row-admin]"));
        Assert.NotNull(cut.Find("[data-test=row-user]"));
        Assert.Equal("2", cut.Find("[data-test=stat-total]").TextContent);
        Assert.Equal("2", cut.Find("[data-test=stat-active]").TextContent);
        Assert.Equal("0", cut.Find("[data-test=stat-inactive]").TextContent);
        Assert.Equal("1", cut.Find("[data-test=stat-admins]").TextContent);
        Assert.Contains("You", cut.Find("[data-test=row-admin]").TextContent);
    }

    [Fact]
    public async Task AddUser_WithValidData_AddsRowAndSavesToStorage()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=add-user]").Click();
        cut.Find("[data-test=new-username]").SetChange("jdoe");
        cut.Find("[data-test=new-fullname]").SetChange("John Doe");
        cut.Find("[data-test=new-email]").SetChange("john@example.com");
        cut.Find("[data-test=new-password]").SetChange("Passw0rd!");
        cut.Find("[data-test=new-role]").SetChange("Admin");
        cut.Find("[data-test=save-new]").Click();

        Assert.NotNull(cut.Find("[data-test=row-jdoe]"));
        Assert.Empty(cut.FindAll("[data-test=add-form]"));
        Assert.Equal("John Doe was added.", Message(cut));
        Assert.Equal("3", cut.Find("[data-test=stat-total]").TextContent);
        Assert.Equal("2", cut.Find("[data-test=stat-admins]").TextContent);
        Assert.Contains("jdoe", Storage.Items[LocalStorageUserRepository.StorageKey]);
    }

    [Fact]
    public async Task AddUser_WithWeakPassword_ShowsErrorAndKeepsForm()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=add-user]").Click();
        cut.Find("[data-test=new-username]").SetChange("jdoe");
        cut.Find("[data-test=new-fullname]").SetChange("John Doe");
        cut.Find("[data-test=new-email]").SetChange("john@example.com");
        cut.Find("[data-test=new-password]").SetChange("weak");
        cut.Find("[data-test=save-new]").Click();

        Assert.Equal("Password must be at least 8 characters.", Message(cut));
        Assert.Contains("alert-error", cut.Find("[data-test=message]").ClassList);
        Assert.NotNull(cut.Find("[data-test=add-form]"));
    }

    [Fact]
    public async Task AddUser_Cancel_HidesForm()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();
        cut.Find("[data-test=add-user]").Click();

        cut.Find("[data-test=cancel-add]").Click();

        Assert.Empty(cut.FindAll("[data-test=add-form]"));
    }

    [Fact]
    public async Task InlineEdit_Save_UpdatesRowAndStorage()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=edit-user]").Click();
        Assert.Equal("Normal User", cut.Find("[data-test=edit-fullname]").GetAttribute("value"));
        cut.Find("[data-test=edit-fullname]").SetChange("Jane Smith");
        cut.Find("[data-test=edit-email]").SetChange("jane@example.com");
        cut.Find("[data-test=edit-role]").SetChange("User");
        cut.Find("[data-test=save-edit]").Click();

        Assert.Empty(cut.FindAll("[data-test=edit-fullname]"));
        Assert.Contains("Jane Smith", cut.Find("[data-test=row-user]").TextContent);
        Assert.Equal("Jane Smith was updated.", Message(cut));
        Assert.Equal("jane@example.com", (await FindUserAsync("user")).Email);
    }

    [Fact]
    public async Task InlineEdit_WithInvalidEmail_ShowsErrorAndStaysInEditMode()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=edit-user]").Click();
        cut.Find("[data-test=edit-email]").SetChange("not-an-email");
        cut.Find("[data-test=save-edit]").Click();

        Assert.Equal("Enter a valid email address.", Message(cut));
        Assert.NotNull(cut.Find("[data-test=edit-email]"));
    }

    [Fact]
    public async Task InlineEdit_NewPassword_LetsUserSignInWithIt()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=edit-user]").Click();
        cut.Find("[data-test=edit-password]").SetChange("Changed123");
        cut.Find("[data-test=save-edit]").Click();
        await Auth.LogoutAsync();

        OperationResult result = await Auth.LoginAsync("user", "Changed123", UserRole.User);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task InlineEdit_Cancel_LeavesUserUnchanged()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=edit-user]").Click();
        cut.Find("[data-test=edit-fullname]").SetChange("Not Saved");
        cut.Find("[data-test=cancel-edit]").Click();

        Assert.Empty(cut.FindAll("[data-test=edit-fullname]"));
        Assert.Equal("Normal User", (await FindUserAsync("user")).FullName);
    }

    [Fact]
    public async Task Toggle_DeactivatesAndReactivatesUser()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=toggle-user]").SetChange(false);

        Assert.Equal("Normal User was deactivated.", Message(cut));
        Assert.Contains("row-inactive", cut.Find("[data-test=row-user]").ClassList);
        Assert.Equal("1", cut.Find("[data-test=stat-inactive]").TextContent);
        Assert.False((await FindUserAsync("user")).IsActive);

        cut.Find("[data-test=toggle-user]").SetChange(true);

        Assert.Equal("Normal User is now active.", Message(cut));
        Assert.True((await FindUserAsync("user")).IsActive);
    }

    [Fact]
    public async Task Toggle_WithStringValue_IsUnderstood()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=toggle-user]").SetChange("false");

        Assert.False((await FindUserAsync("user")).IsActive);
    }

    [Fact]
    public async Task Toggle_OwnAccount_ShowsErrorAndKeepsItActive()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=toggle-admin]").SetChange(false);

        Assert.Equal("You cannot deactivate your own account.", Message(cut));
        Assert.True((await FindUserAsync("admin")).IsActive);
        Assert.True(cut.Find("[data-test=toggle-admin]").HasAttribute("checked"));
    }

    [Fact]
    public async Task Delete_Confirm_RemovesUser()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=delete-user]").Click();
        cut.Find("[data-test=confirm-delete]").Click();

        Assert.Empty(cut.FindAll("[data-test=row-user]"));
        Assert.Equal("Normal User was deleted.", Message(cut));
        Assert.DoesNotContain(await Users.GetUsersAsync(), u => u.Username == "user");
    }

    [Fact]
    public async Task Delete_Cancel_KeepsUser()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=delete-user]").Click();
        cut.Find("[data-test=cancel-delete]").Click();

        Assert.NotNull(cut.Find("[data-test=delete-user]"));
        Assert.Equal(2, (await Users.GetUsersAsync()).Count);
    }

    [Fact]
    public async Task Delete_OwnAccount_ShowsError()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=delete-admin]").Click();
        cut.Find("[data-test=confirm-delete]").Click();

        Assert.Equal("You cannot delete your own account.", Message(cut));
        Assert.NotNull(cut.Find("[data-test=row-admin]"));
    }

    [Theory]
    [InlineData("normal", "row-user")]
    [InlineData("ADMIN@", "row-admin")]
    [InlineData("admin", "row-admin")]
    public async Task Search_FiltersRows(string term, string expectedRow)
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=search]").SetInput(term);

        Assert.Single(cut.FindAll("tbody tr"));
        Assert.NotNull(cut.Find($"[data-test={expectedRow}]"));
    }

    [Fact]
    public async Task Search_WithNoMatches_ShowsEmptyRow()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();

        cut.Find("[data-test=search]").SetInput("nobody-matches");

        Assert.NotNull(cut.Find("[data-test=empty-row]"));
    }

    [Fact]
    public async Task StatusFilter_ShowsOnlyMatchingUsers()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();
        cut.Find("[data-test=toggle-user]").SetChange(false);

        cut.Find("[data-test=status-filter]").SetChange("inactive");
        Assert.NotNull(cut.Find("[data-test=row-user]"));
        Assert.Empty(cut.FindAll("[data-test=row-admin]"));

        cut.Find("[data-test=status-filter]").SetChange("active");
        Assert.NotNull(cut.Find("[data-test=row-admin]"));
        Assert.Empty(cut.FindAll("[data-test=row-user]"));

        cut.Find("[data-test=status-filter]").SetChange("all");
        Assert.Equal(2, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public async Task Message_CanBeDismissed()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();
        cut.Find("[data-test=toggle-user]").SetChange(false);

        cut.Find("[data-test=dismiss-message]").Click();

        Assert.Empty(cut.FindAll("[data-test=message]"));
    }

    [Fact]
    public async Task StartingEdit_ClosesAddFormAndDeleteConfirmation()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();
        cut.Find("[data-test=add-user]").Click();
        cut.Find("[data-test=delete-admin]").Click();

        cut.Find("[data-test=edit-user]").Click();

        Assert.Empty(cut.FindAll("[data-test=add-form]"));
        Assert.Empty(cut.FindAll("[data-test=confirm-delete]"));
        Assert.NotNull(cut.Find("[data-test=edit-fullname]"));
    }

    [Fact]
    public async Task EditingOtherUserAfterItWasDeletedElsewhere_ShowsNotFound()
    {
        IRenderedComponent<ManageUsers> cut = await RenderAsAdminAsync();
        cut.Find("[data-test=edit-user]").Click();
        User user = await FindUserAsync("user");
        await Users.DeleteAsync(user.Id, null);

        cut.Find("[data-test=save-edit]").Click();

        Assert.Equal(UserService.NotFoundError, Message(cut));
    }
}
