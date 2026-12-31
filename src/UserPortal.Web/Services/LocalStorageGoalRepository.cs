using System.Text.Json;
using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Stores each user's goals as one JSON array under its own localStorage key.
/// </summary>
public sealed class LocalStorageGoalRepository(IBrowserStorage storage) : IGoalRepository
{
    /// <summary>Key prefix; the full key is the prefix followed by the owner's user id.</summary>
    public const string StorageKeyPrefix = "userportal.goals.";

    /// <inheritdoc />
    public async Task<GoalLoadResult> GetForUserAsync(Guid ownerId)
    {
        string? json = await storage.GetItemAsync(KeyFor(ownerId));
        if (string.IsNullOrWhiteSpace(json))
        {
            return new GoalLoadResult([], WasUnreadable: false);
        }

        try
        {
            List<Goal>? goals = JsonSerializer.Deserialize(json, GoalJsonContext.Default.ListGoal);
            return new GoalLoadResult(goals ?? [], WasUnreadable: goals is null);
        }
        catch (JsonException)
        {
            return new GoalLoadResult([], WasUnreadable: true);
        }
    }

    /// <inheritdoc />
    public async Task SaveForUserAsync(Guid ownerId, IEnumerable<Goal> goals)
    {
        ArgumentNullException.ThrowIfNull(goals);
        await storage.SetItemAsync(KeyFor(ownerId), JsonSerializer.Serialize(goals.ToList(), GoalJsonContext.Default.ListGoal));
    }

    /// <summary>
    /// Builds the localStorage key for a user's goals.
    /// </summary>
    /// <param name="ownerId">The owner's user id.</param>
    /// <returns>The storage key.</returns>
    public static string KeyFor(Guid ownerId) => StorageKeyPrefix + ownerId.ToString("D");
}
