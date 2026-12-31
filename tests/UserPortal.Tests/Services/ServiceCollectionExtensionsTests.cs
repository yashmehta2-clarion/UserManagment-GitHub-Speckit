using Microsoft.Extensions.DependencyInjection;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

public class ServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData(typeof(IBrowserStorage), typeof(LocalStorageService))]
    [InlineData(typeof(IPasswordHasher), typeof(PasswordHasher))]
    [InlineData(typeof(IUserRepository), typeof(LocalStorageUserRepository))]
    [InlineData(typeof(IUserService), typeof(UserService))]
    [InlineData(typeof(IAuthService), typeof(AuthService))]
    public void AddUserPortalServices_RegistersSingletons(Type serviceType, Type implementationType)
    {
        var services = new ServiceCollection();

        services.AddUserPortalServices();

        Assert.Contains(services, d =>
            d.ServiceType == serviceType
            && d.ImplementationType == implementationType
            && d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddUserPortalServices_RegistersSystemClock()
    {
        var services = new ServiceCollection();

        services.AddUserPortalServices();

        Assert.Contains(services, d => d.ServiceType == typeof(TimeProvider) && d.ImplementationInstance == TimeProvider.System);
    }

    [Fact]
    public void AddUserPortalServices_WithNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ServiceCollectionExtensions.AddUserPortalServices(null!));
    }
}
