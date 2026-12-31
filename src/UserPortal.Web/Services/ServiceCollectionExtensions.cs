using Microsoft.Extensions.DependencyInjection;

namespace UserPortal.Web.Services;

/// <summary>
/// Registers the app's services. In Blazor WebAssembly a singleton lives for the browser tab.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUserPortalServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<IBrowserStorage, LocalStorageService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IUserRepository, LocalStorageUserRepository>();
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IGoalRepository, LocalStorageGoalRepository>();
        services.AddSingleton<IGoalService, GoalService>();
        return services;
    }
}
