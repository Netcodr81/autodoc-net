# Legacy Blazor Server

The primary acceptance fixture uses `AddServerSideBlazor`, `MapBlazorHub` and a Razor host page.
See [the about page](Pages/About.razor) and [the shared component](../Shared/StatusBadge.razor).

The README guide covers the `Counter` component and its `EventCallback<int>`,
the `MainLayout`, the `Shared` project, and the scoped `WeatherService`.
The weather page calls JavaScript `weather.refresh`.
