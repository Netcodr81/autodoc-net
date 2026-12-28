# Architecture: how autodoc-net generates a site

This guide follows a documentation run from a command to the HTML files it
creates. It is intended for developers who are new to the codebase; you do not
need to know the implementation before reading it.

## The big picture

`autodoc-net` reads a Blazor project's source files and produces an offline
documentation website. It does **not** build or run the application being
documented. Instead, it examines project files, C# and Razor source, and
Markdown guides.

```text
Command-line options + optional JSON configuration
                        |
                        v
          Discover projects and source files
                        |
                        v
          Analyze C#, Razor, and Markdown
                        |
                        v
             DocumentationModel
         (entities, links, and diagnostics)
                        |
                        v
          Render HTML, graphs, and assets
                        |
                        v
               Static output folder
```

The **model** is the handoff between analysis and rendering. Think of it as an
in-memory inventory of what the tool found. The renderer reads that inventory;
it does not need to understand how each source file was parsed.

## Projects and responsibilities

| Project | Responsibility | Start reading |
| --- | --- | --- |
| `AutodocNet.Cli` | Parses options, loads configuration, coordinates generation, and reports errors. | [`Program.cs`](../src/AutodocNet.Cli/Program.cs) |
| `AutodocNet.Core` | Discovers source and builds the documentation model. | [`DocumentationAnalyzer.cs`](../src/AutodocNet.Core/DocumentationAnalyzer.cs) |
| `AutodocNet.Renderer` | Converts the model into HTML, search data, graphs, and other site files. | [`SiteGenerator.cs`](../src/AutodocNet.Renderer/SiteGenerator.cs) |
| `AutodocNet.Tests` | Exercises analysis, CLI behavior, and output safety with small temporary projects. | [`SiteTests.cs`](../tests/AutodocNet.Tests/SiteTests.cs) |
| `AutodocNet.E2E` | Packs and installs the tool, then runs it against fixture projects. | [`FixtureTests.cs`](../tests/AutodocNet.E2E/FixtureTests.cs) |
| `AutodocNet.Browser` | Checks generated pages and interactive behavior, including offline navigation. | [`SiteBrowserTests.cs`](../tests/AutodocNet.Browser/SiteBrowserTests.cs) |

The CLI references both Core and Renderer; Renderer also references Core for
the model types. The separate `sample-site` projects provide a small Blazor
application to explore. Projects under `tests/fixtures` are source inputs for
testing different Blazor hosting models.

## 1. Start a documentation run

For example, from the repository root in PowerShell:

```powershell
dotnet run --project src\AutodocNet.Cli\AutodocNet.Cli.csproj -- --project sample-site\SampleSite.csproj --solution sample-site\SampleSite.slnx --config sample-site\autodoc.json --output sample-site\autodoc
```

The `--` separates options for `dotnet run` from options for `autodoc-net`.
See [usage](usage.md) for all options and configuration examples.

[`Program.Run`](../src/AutodocNet.Cli/Program.cs) is the coordinator:

1. `Options.Parse` translates arguments into `AnalysisOptions`.
2. `Configuration.Load` reads an explicitly selected JSON file or the default
   `autodoc.json`, if present.
3. `DocumentationAnalyzer.Analyze` creates the model.
4. `SiteGenerator.Generate` writes the site.
5. The CLI prints diagnostics and a summary, or a handled error and exit code.

Command-line options take precedence over configuration where applicable.
Explicit configuration files also establish the base directory for their
relative guide paths and default output path.

## 2. Discover the inputs

[`ProjectDiscovery`](../src/AutodocNet.Core/ProjectDiscovery.cs) selects a
project from the provided options or, when possible, from the current
directory and a discovered solution. Ambiguous selections produce an error
rather than silently choosing a project.

The discovery code reads `.csproj` and `.slnx` files as XML, and extracts
project entries from `.sln` files. It follows project references using a queue
and remembers visited projects so a project is not analyzed repeatedly.
When a solution is selected or discovered, references outside that solution
are recorded as external instead of traversed. Missing references are also
recorded and reported.

For each project, discovery gathers `.cs` and `.razor` files. It approximates
common SDK default includes and respects supported explicit includes and
removes. It skips common output directories and avoids treating a nested
project's sources as part of its parent project. This is **not** a full MSBuild
evaluation: conditions, dynamic properties, and custom build logic can make the
real build's inputs differ from the files discovered here.

## 3. Analyze source into a model

[`DocumentationAnalyzer.Analyze`](../src/AutodocNet.Core/DocumentationAnalyzer.cs)
runs several passes over the discovered projects:

1. **Razor components.** `ComponentAnalyzer` reads `.razor` files and calls
   `RazorAnalyzer`. The latter uses Razor syntax and text matching to identify
   component usages, directives, routes, render modes, injections, and
   navigation. It wraps `@code` blocks in a synthetic C# class so the C#
   member reader can inspect them.
2. **C# types and members.** `CSharpAnalyzer` uses Roslyn's C# syntax tree to
   inspect declarations, XML summaries, attributes, and members. It can merge
   C# information into a component already found in Razor. A syntax tree
   describes the structure of source code; it is not the running application.
3. **Dependencies and hosting.** `DependencyAnalyzer` looks for recognizable
   dependency-injection registrations, consumers, navigation, and JavaScript
   interop. `RenderModeAnalyzer` uses source evidence to classify hosting and
   estimate effective component render modes.
4. **Relationships and routes.** `GraphBuilder` adds project, containment, and
   injection relationships. `RouteAnalyzer` creates routes and resolves
   component usages, layouts, and navigation where possible.
5. **Guides and ordering.** `GuideDiscovery` loads configured and discovered
   Markdown guides. The analyzer sorts key model collections before returning
   the model.

The passes are ordered for a reason: for example, C# analysis can enrich
components already found in Razor, and route resolution can consider routes
collected from all components.

### What's in the model?

[`DocumentationModel.cs`](../src/AutodocNet.Core/DocumentationModel.cs)
defines the data passed to the renderer. Important examples are:

- `ProjectInfo`, `ComponentInfo`, `ServiceInfo`, and `RouteInfo`: entities the
  site can describe.
- `MemberInfo`: a discovered property, field, or method, including its
  source-derived summary and flags such as parameter or callback.
- `Relationship`: a directed link with a kind, evidence, and an inferred flag.
  Graphs use these links to explain how entities relate.
- `Guide` and `InteropInfo`: Markdown content and JavaScript interop evidence.
- `Diagnostic` and `SourceLocation`: messages and locations that help explain
  what could not be resolved.

For example, if the tool finds `@inject IProductCatalog Products` in the
sample's catalog page, the component records an injected type.
`GraphBuilder` associates that component with a service entry, and the
renderer can display the injection on component and graph pages. This is
source-derived evidence, not proof of what actually happens at runtime.

## 4. Turn the model into pages

[`SiteGenerator.Generate`](../src/AutodocNet.Renderer/SiteGenerator.cs)
creates a `SiteContext`, renders the site's content into an in-memory
collection of files, and then writes those files to the destination.

`SiteContext` indexes entities by identifier and name so page builders can
create links. It also chooses generated URLs, handles name collisions, and
collects eligible local guide assets. The classes in
`AutodocNet.Renderer/Pages` build the different HTML pages;
`Html` supplies the common layout, navigation, and reusable fragments.

[`MarkdownRenderer`](../src/AutodocNet.Renderer/MarkdownRenderer.cs) uses
Markdig to convert guides to HTML with raw HTML disabled. It checks link
schemes and resolves eligible local guide links and assets. Broken or unsafe
links can produce diagnostics.

The output includes:

```text
autodoc/
  index.html                Overview
  projects/                 Project pages
  components/               Component pages
  services/                 Service pages
  routes/                   Route pages
  guides/                   Rendered Markdown guides
  graphs/                   Architecture, component, route, and dependency graphs
  assets/                   CSS, JavaScript, search data, and copied guide assets
  diagnostics.html          Analysis and rendering messages
  interop.html              JavaScript interop evidence
  .autodoc-manifest.json    Generated-file ownership information
  manifest.json             Another copy of the ownership manifest
```

[`GraphPages`](../src/AutodocNet.Renderer/Pages/GraphPages.cs) selects relevant
nodes and relationships for each graph, embeds their data in the page, and
provides a text alternative. The bundled `graph.js` draws the interactive SVG.
`search-index.js` contains generated search data, and the bundled `search.js`
filters it in the browser. These assets are local, so the generated site does
not require a server-side application or internet access to work.

## 5. Protect existing files

The output folder may already contain files the user created. By default, the
generator reads its previous manifest and refuses to overwrite a conflicting
file that is not recorded as generator-owned. Unrelated files and stale
generated files remain in place.

`--clean` changes that behavior: it empties the output directory, **including
unrelated files**, before writing the new site. Both modes reject unsafe
destinations such as the source root or its ancestors. The generator also
checks output paths and symbolic links to avoid writing through a redirected
path. See [usage](usage.md) before using cleanup.

## How to investigate or extend the pipeline

- To change what source information is collected, start with the relevant
  analyzer in `AutodocNet.Core`, then update the model if the renderer needs a
  new kind of data.
- To change how information appears, start with the corresponding page class
  in `AutodocNet.Renderer/Pages` and `SiteContext` for link resolution.
- Add focused unit tests for the analysis or rendering behavior. Use the
  end-to-end or browser tests when a change affects the packaged tool or
  browser interaction.

Source analysis is necessarily incomplete. Computed values, runtime-only
registrations, and project references expressed through MSBuild properties may
not be resolved. Treat inferred results and diagnostics as guidance, not a
replacement for understanding the application. See
[Blazor support and limitations](blazor-support.md) for details.
