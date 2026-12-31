using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using UserPortal.Web.Models;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Helpers;

/// <summary>
/// bUnit base class: registers the real app services, but over in-memory storage.
/// </summary>
public abstract class ComponentTestBase : BunitContext
{
    protected ComponentTestBase()
    {
        Services.AddUserPortalServices();
        Services.AddSingleton<IBrowserStorage>(Storage);
        Services.AddSingleton<TimeProvider>(new FixedTimeProvider());
    }

    protected InMemoryBrowserStorage Storage { get; } = new();

    protected IAuthService Auth => Services.GetRequiredService<IAuthService>();

    protected IUserService Users => Services.GetRequiredService<IUserService>();

    protected NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    protected async Task SignInAsAdminAsync()
    {
        OperationResult result = await Auth.LoginAsync(
            LocalStorageUserRepository.DefaultAdminUsername,
            LocalStorageUserRepository.DefaultAdminPassword,
            UserRole.Admin);
        Assert.True(result.Succeeded, result.Error);
    }

    protected async Task SignInAsUserAsync()
    {
        OperationResult result = await Auth.LoginAsync(
            LocalStorageUserRepository.DefaultUserUsername,
            LocalStorageUserRepository.DefaultUserPassword,
            UserRole.User);
        Assert.True(result.Succeeded, result.Error);
    }

    protected async Task<User> FindUserAsync(string username)
    {
        IReadOnlyList<User> users = await Users.GetUsersAsync();
        return users.Single(u => u.Username == username);
    }
}
