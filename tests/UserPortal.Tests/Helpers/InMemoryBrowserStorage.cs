using UserPortal.Web.Services;

namespace UserPortal.Tests.Helpers;

/// <summary>
/// Stands in for window.localStorage in tests. Stores real JSON strings, like the browser.
/// </summary>
public sealed class InMemoryBrowserStorage : IBrowserStorage
{
    public Dictionary<string, string> Items { get; } = [];

    public ValueTask<string?> GetItemAsync(string key) =>
        ValueTask.FromResult<string?>(Items.TryGetValue(key, out string? value) ? value : null);

    public ValueTask SetItemAsync(string key, string value)
    {
        Items[key] = value;
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveItemAsync(string key)
    {
        Items.Remove(key);
        return ValueTask.CompletedTask;
    }
}
