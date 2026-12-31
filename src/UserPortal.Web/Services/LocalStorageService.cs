using Microsoft.JSInterop;

namespace UserPortal.Web.Services;

/// <summary>
/// Reads and writes window.localStorage through JavaScript interop.
/// </summary>
/// <param name="jsRuntime">The Blazor JavaScript runtime.</param>
public sealed class LocalStorageService(IJSRuntime jsRuntime) : IBrowserStorage
{
    public ValueTask<string?> GetItemAsync(string key) =>
        jsRuntime.InvokeAsync<string?>("localStorage.getItem", key);

    public ValueTask SetItemAsync(string key, string value) =>
        jsRuntime.InvokeVoidAsync("localStorage.setItem", key, value);

    public ValueTask RemoveItemAsync(string key) =>
        jsRuntime.InvokeVoidAsync("localStorage.removeItem", key);
}
