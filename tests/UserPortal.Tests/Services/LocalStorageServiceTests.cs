using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using UserPortal.Web.Services;

namespace UserPortal.Tests.Services;

/// <summary>
/// Uses bUnit's JavaScript interop fake to check the exact localStorage calls.
/// </summary>
public class LocalStorageServiceTests : BunitContext
{
    private LocalStorageService CreateService() => new(Services.GetRequiredService<IJSRuntime>());

    [Fact]
    public async Task GetItemAsync_CallsLocalStorageGetItem()
    {
        JSInterop.Setup<string?>("localStorage.getItem", "key").SetResult("value");

        string? value = await CreateService().GetItemAsync("key");

        Assert.Equal("value", value);
    }

    [Fact]
    public async Task SetItemAsync_CallsLocalStorageSetItem()
    {
        JSInterop.SetupVoid("localStorage.setItem", "key", "value").SetVoidResult();

        await CreateService().SetItemAsync("key", "value");

        JSInterop.VerifyInvoke("localStorage.setItem");
    }

    [Fact]
    public async Task RemoveItemAsync_CallsLocalStorageRemoveItem()
    {
        JSInterop.SetupVoid("localStorage.removeItem", "key").SetVoidResult();

        await CreateService().RemoveItemAsync("key");

        JSInterop.VerifyInvoke("localStorage.removeItem");
    }
}
