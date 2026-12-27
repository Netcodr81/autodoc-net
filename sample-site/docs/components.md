# Component guide

| Component | What to inspect |
|-----------|-----------------|
| `Catalog` | Interactive Server, DI, JS interop, filtering and `ProductCard` usage |
| `ProductCard` | Parameters, `EventCallback<Product>` and the `Badge` reference |
| `Counter` | Interactive Server and `CounterButton` event callbacks |
| `CounterButton` | `Step` parameter and `EventCallback<int>` |
| `ProductDetails` | Interactive Server and parameterized `/products/{id:int}` route |
| `Home` | Static server-rendered landing page |
| `Badge` | Razor component in a referenced project |

The site uses a shared `MainLayout`, and the generated documentation shows component usage and route links.

Return to the [architecture guide](architecture.md).
