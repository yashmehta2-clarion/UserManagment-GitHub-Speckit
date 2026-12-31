using System.Text.Json.Serialization;
using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Source-generated JSON metadata for goals, so saving and loading keeps working after the app
/// is trimmed on publish. Statuses are stored as text ("Active", "Completed").
/// </summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<Goal>))]
internal sealed partial class GoalJsonContext : JsonSerializerContext
{
}
