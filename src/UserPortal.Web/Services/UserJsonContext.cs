using System.Text.Json.Serialization;
using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Source-generated JSON metadata, so saving and loading users keeps working
/// after the app is trimmed on publish. Roles are stored as text ("Admin", "User").
/// </summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<User>))]
internal sealed partial class UserJsonContext : JsonSerializerContext
{
}
