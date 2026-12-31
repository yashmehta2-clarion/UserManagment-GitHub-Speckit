namespace UserPortal.Web.Services;

/// <summary>
/// Key/value storage in the browser. Implemented with window.localStorage.
/// </summary>
public interface IBrowserStorage
{
    ValueTask<string?> GetItemAsync(string key);

    ValueTask SetItemAsync(string key, string value);

    ValueTask RemoveItemAsync(string key);
}
