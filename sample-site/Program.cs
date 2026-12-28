using SampleSite.Components;
using SampleSite.Services;
using SampleSite.Shared;

var builder = WebApplication.CreateBuilder(args);

// Catalog data is shared across the app; the cart is scoped to the current circuit.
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
