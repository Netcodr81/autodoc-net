using SampleSite.Components;
using SampleSite.Services;
using SampleSite.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<IProductCatalog, ProductCatalog>();
builder.Services.AddScoped<CartState>();
builder.Services.AddSingleton<CatalogSeed>();

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
