using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Loads and saves the complete user list.
/// </summary>
public interface IUserRepository
{
    Task<IReadOnlyList<User>> GetAllAsync();

    Task SaveAllAsync(IEnumerable<User> users);
}
