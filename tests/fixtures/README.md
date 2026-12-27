# Blazor source fixtures

These independent .NET 10 source projects are inputs to `autodoc-net`; the generator
must not build or run them. They are deliberately not in the root solution. The
shared Razor class library is referenced explicitly and contains no external package
references. The WebAssembly projects use only the package references required by
the SDK/model; there is no external data service or generated output in this tree.

| Fixture | Project / entry point | Hosting model and effective modes | Source evidence |
| --- | --- | --- | --- |
| `BlazorServer` | `BlazorServer/BlazorServer.csproj`, `Program.cs` | Legacy Blazor Server; `App` router, route views and layout | `AddServerSideBlazor`, `MapBlazorHub`, `MapFallbackToPage`, Razor `_Host.cshtml` with `ServerPrerendered`; `/`, `/about` and `/weather`; scoped service DI including `WeatherService`, `@inject`, parameters, `EventCallback<int>`, shared component and `weather.refresh` JS interop |
| `BlazorWasm` | `BlazorWasm/BlazorWasm.csproj`, `Program.cs` | Standalone WebAssembly; all components run in the browser | `WebAssemblyHostBuilder`, `RootComponents.Add`, `wwwroot/index.html`, `blazor.webassembly.js`; `/` and `/about`; DI, callbacks, JS interop and Shared reference |
| `Shared` | `Shared/Shared.csproj` | Razor SDK class library, not a host | `StatusBadge`, `ActionButton` (`EventCallback`), `FixtureMessage`; referenced by every application |
| `BlazorWebAppStatic` | `BlazorWebAppStatic/BlazorWebAppStatic.csproj`, `Program.cs` | Modern static SSR; no interactive render mode | `AddRazorComponents`, `MapRazorComponents`, `Routes` router, static `/` and `/about`, layout, DI and shared component |
| `BlazorWebAppServer` | `BlazorWebAppServer/BlazorWebAppServer.csproj`, `Program.cs` | Modern interactive server; global `Routes` mode inherited by pages and child components | `AddInteractiveServerComponents`, `AddInteractiveServerRenderMode`, `@rendermode InteractiveServer`, `/` and `/about`, DI, callback and JS interop |
| `BlazorWebAppWasm` | `BlazorWebAppWasm/BlazorWebAppWasm.csproj` plus nested `BlazorWebAppWasm.Client/BlazorWebAppWasm.Client.csproj` | Static host `/`; client `/client` is Interactive WebAssembly | Host `AddInteractiveWebAssemblyComponents`, `AddInteractiveWebAssemblyRenderMode`, `AddAdditionalAssemblies`, `AdditionalAssemblies`; client `WebAssemblyHostBuilder`, `@rendermode InteractiveWebAssembly`, DI and JS interop |
| `BlazorWebAppAuto` | `BlazorWebAppAuto/BlazorWebAppAuto.csproj` plus nested `BlazorWebAppAuto.Client/BlazorWebAppAuto.Client.csproj` | Static host `/`; client `/client` is Interactive Auto (initial server, then WebAssembly) | Host `AddInteractiveServerComponents` and `AddInteractiveWebAssemblyComponents`, both render-mode mappings and `AddAdditionalAssemblies`; client `WebAssemblyHostBuilder`, `@rendermode InteractiveAuto`, DI and JS interop |
| `BlazorWebAppMixed` | `BlazorWebAppMixed/BlazorWebAppMixed.csproj` plus nested `BlazorWebAppMixed.Client/BlazorWebAppMixed.Client.csproj` | Global server mode for the router; independent WebAssembly, Interactive Auto and server-no-prerender boundaries | `Routes @rendermode="InteractiveServer"` applies to `/` and `/overrides`; sibling islands in `App` use explicit `InteractiveWebAssembly`, `InteractiveAuto`, and `new InteractiveServerRenderMode(prerender: false)`. The islands are siblings, not nested interactive roots; distinct client components and a host-only component show boundaries |

The primary acceptance path is `BlazorServer`. Its `README.md` is an example
Markdown guide; `Pages/Index.razor` uses a scoped service, a service from the
referenced library, the shared badge, a local counter with an event callback, and
JS interop. All routes and fake data are deterministic. To inspect manually without
changing the fixture source, point the generator at an explicit `.csproj` above.
