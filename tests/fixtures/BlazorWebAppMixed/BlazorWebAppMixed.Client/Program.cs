using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddSingleton<FixtureMessage>();
await builder.Build().RunAsync();
