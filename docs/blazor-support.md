# Blazor support and limitations

The generator works from `.razor` and `.cs` sources. It never builds or runs the analyzed application. The source model records explicit/effective render mode and evidence; if it cannot infer a mode it displays `Unknown`.

| Fixture | Hosting / render mode | Expected evidence |
|---------|-----------------------|-------------------|
| `BlazorServer` | Legacy Blazor Server | `AddServerSideBlazor` / `MapBlazorHub`; default Interactive Server |
| `BlazorWasm` | Standalone WebAssembly | `Microsoft.NET.Sdk.BlazorWebAssembly` or `WebAssemblyHostBuilder` |
| `BlazorWebAppStatic` | Blazor Web App static SSR | `AddRazorComponents` / `MapRazorComponents` without a component override |
| `BlazorWebAppServer` | Interactive Server | `AddInteractiveServerComponents` and explicit component/instance mode |
| `BlazorWebAppWasm` | Interactive WebAssembly | Client project and `AddInteractiveWebAssemblyComponents` |
| `BlazorWebAppAuto` | Interactive Auto | Client project and component/instance `InteractiveAuto` |
| `BlazorWebAppMixed` | Mixed component/route boundaries | Global/instance inheritance and explicit overrides |

Components include Razor parameters, cascading parameters, event callbacks, routes, layout, usages, injected types, navigation and JS interop when statically visible. C# public members and XML documentation are merged with Razor `@code` and partial code-behind. DI registrations recognize common generic singleton/scoped/transient registrations; factory registrations are identified but not executed. External NuGet/framework types are identified when present in source and their internals are not documented.

Dynamic route strings, computed JS interop targets, runtime-only service registration and project references expressed through MSBuild properties may not be resolvable. Such cases are marked unknown or reported diagnostically; this tool does not evaluate untrusted MSBuild code or use reflection on compiled application DLLs. Projects outside an explicitly selected solution are reported as external and are not traversed.
