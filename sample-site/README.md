# Trailhead sample

A small .NET 10 Blazor Web App for trying out `autodoc-net`. It uses no database or external service.

## Run the application

From this directory:

```bash
dotnet run --project SampleSite.csproj
```

Open the URL printed by .NET. Routes include `/`, `/catalog`, `/products/1`, `/counter`, and `/about`.

## Generate documentation

From this directory, with `autodoc-net` installed:

```bash
autodoc-net
```

The default preserves existing output files. To empty the output directory before generating, use `autodoc-net --clean`; this also removes unrelated files in that directory.

If you installed an earlier local build, update it from the repository root first:

```bash
dotnet tool update --global autodoc-net --version 0.1.2 --add-source ./artifacts/packages
```

Or from the repository root, without installing the tool:

```bash
dotnet run --project src/AutodocNet.Cli/AutodocNet.Cli.csproj -- --project sample-site/SampleSite.csproj --solution sample-site/SampleSite.slnx --config sample-site/autodoc.json --output sample-site/autodoc
```

Open `autodoc/index.html`, or serve it:

```bash
python -m http.server 8080 --directory autodoc
```

## What to explore

- The [architecture guide](docs/architecture.md) explains the projects and services.
- The [component guide](docs/components.md) lists parameters, callbacks and render modes.
- The generated graphs show component usage, routes, DI and the referenced shared project.
- Search for `ProductCard`, `CartState`, or `Badge`.
