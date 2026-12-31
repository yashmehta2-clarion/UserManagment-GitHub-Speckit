using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// User management operations used by the admin grid.
/// </summary>
public interface IUserService
{
    Task<IReadOnlyList<User>> GetUsersAsync();

    Task<OperationResult> CreateAsync(UserInput input);

    Task<OperationResult> UpdateAsync(Guid id, UserInput input);

    Task<OperationResult> SetActiveAsync(Guid id, bool isActive, Guid? currentUserId);

    Task<OperationResult> DeleteAsync(Guid id, Guid? currentUserId);
}
