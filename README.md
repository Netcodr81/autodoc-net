# autodoc-net

`autodoc-net` creates offline static HTML documentation for Blazor source projects. It is inspired by Compodoc's workflow, not an Angular tool or a copy of Compodoc.

## Install and use

Requires the .NET 10 SDK/runtime or newer. Once published:

```bash
dotnet tool install --global autodoc-net
autodoc-net
```

### Build, pack, and install from source

From the repository root, create a Release NuGet package:

```bash
dotnet pack src/AutodocNet.Cli/AutodocNet.Cli.csproj -c Release -o artifacts/packages
```

`dotnet pack` builds the tool and writes `autodoc-net.0.1.2.nupkg` to `artifacts/packages`; it does not install it. Install that package as a global .NET tool:

```bash
dotnet tool install --global autodoc-net --version 0.1.2 --source ./artifacts/packages
autodoc-net --version
```

The version must match the `<Version>` in `src/AutodocNet.Cli/AutodocNet.Cli.csproj`. `--source` restricts installation to the local package directory. If the tool is already installed, use `dotnet tool update` with the same options instead of `dotnet tool install`. For release validation and publishing, see [release instructions](docs/releasing.md).

### Run the tool

Run it in a project directory or choose a project explicitly:

```bash
autodoc-net --project ./src/MyApp/MyApp.csproj
autodoc-net --solution ./MyApp.slnx --project ./src/MyApp/MyApp.csproj --output ./autodoc
```

To empty the output directory before regenerating it, add `--clean` (aliases: `--empty` and `--empty-output`). This deletes all contents, including unrelated files; it is off by default.

The output is a static site. Open `autodoc/index.html` or serve the directory with any static web server (for example `python -m http.server --directory autodoc`). No runtime dependency on a hosted service, CDN, or analyzed application is required. The initial package installation may require network access; generation and browsing do not.

The site includes components and public C# members, Razor parameters/callbacks, layouts and usages, DI services/registrations/injections, routes/navigation, JavaScript interop, project references, searchable Markdown guides, and interactive architecture, dependency, component and routing graphs. Theming, coverage reports, live preview, API hosting, and compiled-application-DLL generation are not part of v1.

See [usage](docs/usage.md), [architecture](docs/architecture.md), [Blazor support](docs/blazor-support.md), and [release instructions](docs/releasing.md).

To try it immediately, see the [Trailhead sample site](sample-site/README.md).

