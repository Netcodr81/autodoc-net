# Architecture

Trailhead has two projects:

- `SampleSite`: a Blazor Web App with interactive server pages and static pages.
- `SampleSite.Shared`: a referenced Razor class library with the `Badge` component and shared types.

`ProductCatalog` implements `IProductCatalog` and uses the singleton `CatalogSeed`. `CartState` is scoped so it tracks products for a circuit.

## Data flow

`Catalog` injects `IProductCatalog`, `CartState`, and `IJSRuntime`. It renders `ProductCard`, which invokes an event callback when a product is selected. `Badge` is rendered from the referenced Razor library.

See the [component guide](components.md) or return to the [sample overview](../README.md).
