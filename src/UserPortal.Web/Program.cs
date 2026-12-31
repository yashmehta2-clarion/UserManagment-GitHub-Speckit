using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using UserPortal.Web;
using UserPortal.Web.Services;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddUserPortalServices();

WebAssemblyHost host = builder.Build();

// Restore a signed-in session from localStorage before the first page renders.
await host.Services.GetRequiredService<IAuthService>().InitializeAsync();

await host.RunAsync();
