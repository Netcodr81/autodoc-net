# Implementation Plan: autodoc-net

**Date**: 2026-12-27 | **Status**: Implemented; 29 tasks completed and 30 tests passing | **Spec**: Requirements below, elicited from the user

## Summary

Build `autodoc-net`, a Compodoc-inspired documentation generator for .NET, starting with Blazor. A developer installs a global .NET tool and runs `autodoc-net` from a project directory to generate a static HTML site. The MVP includes offline, interactive navigation and diagrams, dependency graphs, and Markdown guides. It must document the selected project and its referenced in-solution projects using source analysis, not a build or execution of the analyzed application, and must never rely on compiled application DLLs. All Blazor rendering models require end-to-end fixtures, including a simple Blazor Server acceptance fixture. Theming and coverage (test or documentation coverage) are deferred.

## Requirements

| ID | Priority | Requirement |
|----|----------|-------------|
| REQ-001 | P1 | Deliver an installable global .NET tool named `autodoc-net`; the minimum supported .NET version is 10. |
| REQ-002 | P1 | Run from a project directory, with deterministic discovery and explicit selection of solution/project; analyze the selected project and all referenced projects within the solution. |
| REQ-003 | P1 | Generate a portable static HTML site, with local search, offline assets, and interactive navigation; never execute or build the analyzed application. |
| REQ-004 | P1 | Document Razor components, their C# members and XML comments, parameters and callbacks/events, cascading parameters, layouts, and component usage/hierarchy. |
| REQ-005 | P1 | Document C# services and DI registrations and injections, routes and navigation, and JS interop; include project references and identify external types without documenting their internals. |
| REQ-006 | P1 | Provide interactive dependency graphs and architecture, component hierarchy, and routing diagrams with cross-links and honest uncertainty. |
| REQ-007 | P1 | Include Markdown guides, using Compodoc-inspired discovery and explicit configuration for content/navigation when needed. |
| REQ-008 | P1 | Support legacy Blazor Server and standalone WebAssembly plus modern Blazor Web App static SSR, Interactive Server, Interactive WebAssembly, and Interactive Auto; expose component/route effective render modes and mixed-mode boundaries. |
| REQ-009 | P1 | Provide end-to-end fixtures for every listed rendering model, including a simple Blazor Server application; fixtures are generated/served and validated offline. |
| REQ-010 | P1 | Preserve source-only operation, deterministic output, actionable diagnostics, and privacy; do not upload source or require a service. |
| REQ-011 | P1 | Provide usable installation, CLI/configuration, troubleshooting, and hosting documentation, plus a repeatable CI/package validation path. |
| REQ-012 | P1 | Provide a maintainable .NET implementation and tests for project discovery, static analysis, output contracts, and browser interactions. |
| REQ-013 | P2 | Keep theming, test/documentation coverage reports, live edit/preview, API hosting, and generation from compiled application DLLs out of MVP. |

## Technical Context

- **Workspace**: The repository starts empty; this plan is a greenfield design proposal, not a migration or an existing-code assessment. No upstream spec, constitution, knowledge graph, or topology was present. The requirements above are the source of truth; no topology labels are assumed.
- **Language/target**: C#; .NET 10 minimum. Target the tool at `net10.0` (not the installed SDK version); use .NET 10-compatible dependencies and test on an installed .NET 10 SDK in CI. Support Windows, macOS and Linux. The host's .NET 11 installation is not a minimum-version guarantee.
- **Parsing**: Microsoft.CodeAnalysis.CSharp / Roslyn for C# syntax and symbols; use a Razor-aware parser for `.razor` structure, markup, directives, and expressions. Prefer Microsoft.AspNetCore.Razor.Language from the .NET 10 SDK/compiler ecosystem when its API and packaging are confirmed; if unsuitable, evaluate a pinned Razor parser that covers directives, component tags and `@code`, with explicit limitations and a compatibility test. Do not parse Razor by regex alone. Razor `@code` and code-behind must be reconciled as one component.
- **Project discovery**: Prefer MSBuild evaluation for SDK projects through an explicit, pinned `Microsoft.Build.Locator` / MSBuild integration, with source-only inputs. Do not use `dotnet build`, `dotnet run`, project targets, or untrusted project extensions. Validate exact evaluator behavior and trust boundaries before implementation; if MSBuild evaluation can import/execute arbitrary project code, use a safe XML-based fallback for project graph and explicit source includes rather than running that behavior. Prefer direct .NET 10 SDK assemblies for Razor when compatible and document packaging. A local offline SDK/reference-pack cache may be consulted for framework identities; analyzed application sources and DLLs are not a replacement for source.
- **Project graph**: Parse `.sln`/`.slnx` for explicit solution selection; in project mode discover the nearest unambiguous solution and selected project (or explicitly select a project), traverse project references recursively, and distinguish a project directory from a solution file. External project references are not read; referenced projects in the selected solution are analyzed, and an out-of-solution reference is surfaced as external/unknown rather than silently traversed. The CLI must report ambiguity and require `--project`/`--solution` when applicable. No implicit project build or NuGet restore; if a project needs a dependency for reliable semantic resolution, do not fetch it automatically. External types are identified by name/namespace when possible, with resolution caveats.
- **Site**: Static HTML with embedded/bundled JavaScript and CSS; no backend, CDN, remote fonts, runtime fetches, analytics or telemetry. Use a small bundled interactive graph renderer (for example an appropriately licensed, vendored/build-time bundled library) or a project-owned SVG renderer. The offline static site and package operation are distinct from initial NuGet installation, which may require network access.
- **Storage**: No application database; a serializable in-memory documentation model plus optional machine-readable JSON as a future extension, not an MVP requirement. No user data is uploaded.
- **Testing**: xUnit for unit/contract tests; fixtures as source projects; black-box `dotnet tool` package installation from a local feed; browser tests using Playwright, with local browser binaries and assets. Every rendering-model fixture gets its own CLI-to-site/browser end-to-end run; an offline browser run is mandatory.
- **Proposed limits**: Target a representative 100-component solution in under 30 seconds on a typical developer machine (excluding cold SDK/package setup), and graph rendering/navigation under 2 seconds for 100 nodes; these are provisional performance goals, not user commitments. No deployment/hosting service is required.

## Constitution Check

No repository constitution exists. The following rules are derived from the explicit requirements and must be checked before completion:

- **Static and private**: No analyzed-project build/run, no runtime code generation or dynamic DI inspection, no source upload, no outbound requests at generation or site-use time. Package install is the only expected network-dependent operation.
- **Truthful analysis**: Unknown relationships must be explicit; no fabricated services, routes, dependencies, or render modes. Distinguish confirmed facts from inferred relationships and expose source locations.
- **Offline and portable**: HTML, graph assets, search index, images, and guides must work from the output directory via a static host or `file://` when supported; `file://` must not be a required browser mode if it breaks a chosen asset strategy, but a local static HTTP host must work with all external networking disabled.
- **Safe by default**: Never modify source, install dependencies into the analyzed project, execute user-defined project logic, or clear an arbitrary output folder. Use a generator-owned manifest and refuse unsafe/nonempty destinations unless `--clean` is explicitly authorized and only removes manifest-owned generated paths.
- **Maintainable**: Separate discovery, parsing/model, graph construction, rendering and CLI; use deterministic output and representative tests.

## Applied Guidelines

No matching migration/transformation guideline is available for greenfield C#/.NET/Blazor; the lookup returned only Struts-to-Spring, which is not applicable. Use .NET, Blazor and Roslyn official references below as implementation guidance. Do not copy Compodoc's implementation or assets; follow its user-visible workflows and original implementation.

## CLI and Configuration (proposed defaults)

| Surface | Proposed contract |
|---------|-------------------|
| Install | `dotnet tool install --global autodoc-net` (package ID/command: `autodoc-net`; publication is a later release step, not a v1 prerequisite) |
| Default | `autodoc-net` discovers a project/solution in the current directory and emits `./autodoc` |
| Explicit | `autodoc-net --project ./src/MyApp/MyApp.csproj`; `autodoc-net --solution ./MyApp.slnx --project ./src/MyApp/MyApp.csproj` |
| Output | `--output <dir>`; default `./autodoc`; if selected output is under source, exclude it from analysis |
| Config | `--config <file>`; auto-discover `autodoc.json` at the selected project/solution root; CLI flags override config, config overrides built-in defaults |
| UX | `--name <title>`, `--docs <glob>` (repeatable), `--exclude <glob>` (repeatable), `--verbose`, `--help`, `--version` |
| Exit codes | `0` success; `1` generation failure; `2` invalid arguments/configuration or ambiguous project selection; `3` unsupported or unreadable project/analysis input |
| Diagnostics | Print summary and actionable warnings; no `--strict` requirement for MVP, but a future strict mode can fail on unsupported constructs. Do not silently suppress warnings. |

Example optional config (paths relative to config file):

```json
{
  "title": "My Blazor App",
  "output": "autodoc",
  "docs": ["README.md", "docs/**/*.md"],
  "exclude": ["**/bin/**", "**/obj/**", "**/wwwroot/lib/**"],
  "guides": [
    { "title": "Overview", "path": "README.md" },
    { "title": "Architecture", "path": "docs/architecture.md" }
  ]
}
```

Markdown behavior: discover root `README.md` and `docs/**/*.md` (case-insensitive, excluding generated output); use explicit `guides` for display title/order; otherwise sort alphabetically by relative path, with the root README first. Resolve relative links and image assets, support fenced code and headings, and render guides into static pages with internal navigation. Warn for broken internal links; never fetch external URLs during generation. Unsafe raw HTML and dangerous URL schemes must not run. A single accessible default visual style is included; theming configuration is not.

## Implementation Steps

### Phase 1: Setup and tooling

#### 1.1 [Plan item] Scaffold a .NET 10 tool and package contract

- **Requirements**: REQ-001, REQ-011, REQ-012
- **Design inputs**: Requirements above; proposed CLI and config.
- **Description**: Create a solution, a global tool project, core and renderer projects, a test project and a fixture root. Configure NuGet package ID/command, CI, analyzers, and central dependency versions. Confirm global installation from a local package feed.
- [x] T001 [Plan:1.1] Create `autodoc-net.slnx`, `Directory.Build.props`, and `Directory.Packages.props` with `net10.0`, central dependency versions, nullable analysis and warnings-as-errors.
- [x] T002 [Plan:1.1] Create `src/AutodocNet.Cli/AutodocNet.Cli.csproj` as a global .NET tool with package/command `autodoc-net` and `src/AutodocNet.Cli/Program.cs` as its entry point.
- [x] T003 [P] [Plan:1.1] Create `src/AutodocNet.Core/AutodocNet.Core.csproj`, `src/AutodocNet.Renderer/AutodocNet.Renderer.csproj`, and `tests/AutodocNet.Tests/AutodocNet.Tests.csproj` with project references and test framework configuration.
- [x] T004 [P] [Plan:1.1] Add `.github/workflows/ci.yml` to run .NET 10 tests and pack/install the global tool from a local feed; add `.gitignore` for generated outputs and fixture build outputs.

#### 1.2 [Plan item] Define CLI/configuration and deterministic diagnostics

- **Requirements**: REQ-002, REQ-003, REQ-010, REQ-011, REQ-012
- **Design inputs**: Proposed CLI/config contract.
- **Description**: Implement explicit flags, project/solution selection, safe output handling, standard exit codes, configuration precedence, and actionable source diagnostics.
- [x] T005 [Plan:1.2] Implement options/config loading and precedence in `src/AutodocNet.Cli/Options.cs` and `src/AutodocNet.Cli/Configuration.cs`.
- [x] T006 [Plan:1.2] Add stable `src/AutodocNet.Core/Diagnostics.cs`, command exit handling in `src/AutodocNet.Cli/Program.cs`, and `tests/AutodocNet.Tests/CliTests.cs`.

### Phase 2: Foundational source and project analysis

#### 2.1 [Plan item] Discover and model the project graph without executing it

- **Requirements**: REQ-002, REQ-005, REQ-010, REQ-012
- **Design inputs**: Project discovery and safety contracts above.
- **Description**: Traverse explicit project references (including shared class libraries), classify Blazor hosting models, and resolve source includes without building. External references and missing project files are represented explicitly; no automatic restore or execution.
- [x] T007 [Plan:2.1] Implement `src/AutodocNet.Core/ProjectDiscovery.cs` for solution/project selection, project-reference traversal, SDK style and source/include handling.
- [x] T008 [Plan:2.1] Add `src/AutodocNet.Core/DocumentationModel.cs` and `src/AutodocNet.Core/SourceLocation.cs` for symbols, components, services, routes, render modes, relationships and evidence.
- [x] T009 [Plan:2.1] Add `tests/AutodocNet.Tests/ProjectDiscoveryTests.cs` covering `.sln`/`.slnx`, ambiguity, recursive project refs, exclusions, external refs and no-build/no-network operation.

#### 2.2 [Plan item] Implement Razor/C# source analysis and render-mode evidence

- **Requirements**: REQ-004, REQ-005, REQ-008, REQ-010, REQ-012
- **Design inputs**: Parsing and hosting-model guidance above.
- **Description**: Reconcile Razor syntax, directives, C# code-behind and `@code`; use Roslyn semantic data when resolvable and record fallback/unknowns. Recognize component parameters, callbacks, cascading values, layouts, routes, injection, JS interop, project hosting flags and render mode declarations. Track effective mode separately from explicit declarations; show inheritance and uncertainty for dynamic/mixed cases.
- [x] T010 [Plan:2.2] Implement `src/AutodocNet.Core/RazorAnalyzer.cs` for Razor components, markup usage, directives, parameters, events and layouts; reconcile partial classes in `src/AutodocNet.Core/ComponentAnalyzer.cs`.
- [x] T011 [Plan:2.2] Implement `src/AutodocNet.Core/CSharpAnalyzer.cs` for Roslyn symbols, XML documentation and services, plus `src/AutodocNet.Core/DependencyAnalyzer.cs` for explicit DI registrations, injections and JS interop calls.
- [x] T012 [Plan:2.2] Implement `src/AutodocNet.Core/RenderModeAnalyzer.cs` and `src/AutodocNet.Core/RouteAnalyzer.cs` for hosting, render mode, route and navigation evidence; capture effective versus explicit mode and link route targets.
- [x] T013 [Plan:2.2] Add `tests/AutodocNet.Tests/RazorAnalyzerTests.cs`, `tests/AutodocNet.Tests/DependencyAnalyzerTests.cs` and `tests/AutodocNet.Tests/RenderModeAnalyzerTests.cs` covering source aliases, partial components, parameters/callbacks, routing, DI, interop and unknown/dynamic cases.

### Phase 3: Documentation, graphs and guides

#### 3.1 [Plan item] Generate component, service and project reference documentation

- **Requirements**: REQ-004, REQ-005, REQ-008, REQ-010
- **Design inputs**: Shared documentation model and static analysis.
- **Description**: Include public C# member signatures, XML comments, source locations, type links, component parameters and callbacks, cascading parameters, layouts and component usages. Service pages show registration lifetime/implementation, injections/consumers and unresolved cases; route pages show parameters, link targets and render mode. Classify JS interop declarations/calls and module usage; project pages show in-solution and external references.
- [x] T014 [US1] [Plan:3.1] Implement `src/AutodocNet.Renderer/Pages/ComponentPages.cs` and `src/AutodocNet.Renderer/Pages/ServicePages.cs` for component and service details.
- [x] T015 [US1] [Plan:3.1] Implement `src/AutodocNet.Renderer/Pages/RoutePages.cs` and `src/AutodocNet.Renderer/Pages/ProjectPages.cs` for routes, navigation, interop evidence and project references.

#### 3.2 [Plan item] Build interactive dependency and architecture diagrams

- **Requirements**: REQ-003, REQ-006, REQ-010, REQ-012
- **Design inputs**: Model relationship edges and evidence, Compodoc features.
- **Description**: Provide interactive architecture/project, component hierarchy/usage, and route/navigation diagrams; separate a dependency graph of DI/service/project relationships. Support pan/zoom, legend, filters, selection with linked detail, keyboard focus, and accessible text alternatives. Distinguish confirmed and inferred edges, and expose unknown/unresolved relationships.
- [x] T016 [US2] [Plan:3.2] Implement `src/AutodocNet.Core/GraphBuilder.cs` for typed, deduplicated project, DI, component and route edges with explicit evidence and stable IDs.
- [x] T017 [US2] [Plan:3.2] Implement `src/AutodocNet.Renderer/Pages/GraphPages.cs` and `src/AutodocNet.Renderer/assets/graph.js` for accessible graph controls, filters, pan/zoom and cross-links.
- [x] T018 [US2] [Plan:3.2] Add `tests/AutodocNet.Tests/GraphTests.cs` and `tests/AutodocNet.Browser/GraphBrowserTests.cs` to assert relationship direction, legend, linked navigation and offline browser interaction.

#### 3.3 [Plan item] Build offline static site, search and Markdown guides

- **Requirements**: REQ-003, REQ-007, REQ-010, REQ-012
- **Design inputs**: Compodoc feature/usage guidance and proposed Markdown config.
- **Description**: Render a persistent left navigation and main content, overview, generated index, guides and local search index. Resolve internal links/images, prevent unsafe HTML, bundle local assets, and use stable names/relative URLs. Determinism means identical source/config produce identical output bytes except for explicitly documented version metadata.
- [x] T019 [US3] [Plan:3.3] Implement `src/AutodocNet.Renderer/SiteGenerator.cs`, `src/AutodocNet.Renderer/Pages/IndexPages.cs` and `src/AutodocNet.Renderer/assets/site.css` for navigation, overview and portable relative links.
- [x] T020 [US3] [Plan:3.3] Implement `src/AutodocNet.Renderer/MarkdownRenderer.cs` and `src/AutodocNet.Renderer/assets/search.js` for guide ordering, link/image resolution, safe rendering and local search.
- [x] T021 [US3] [Plan:3.3] Add `tests/AutodocNet.Tests/SiteTests.cs` for guide discovery, safe Markdown, link resolution, offline assets, stable output and missing-link diagnostics.

### Phase 4: Rendering-model and end-to-end validation

#### 4.1 [Plan item] Provide all rendering-model end-to-end fixtures

- **Requirements**: REQ-008, REQ-009, REQ-012
- **Design inputs**: User-confirmed requirement for all end-to-end fixtures; Microsoft Blazor render modes reference.
- **Description**: Create distinct source fixtures for legacy Blazor Server, standalone Blazor WebAssembly, and modern Blazor Web App static SSR, Interactive Server, Interactive WebAssembly, and Interactive Auto. An additional mixed-mode fixture checks boundaries/inheritance. The simple Server fixture is the primary acceptance example. Use template-like source fixture projects; preseed source data (no external data service). Bogus is optional only if genuinely useful for deterministic fake data and is not a runtime dependency of `autodoc-net`.
- [x] T022 [US4] [Plan:4.1] Add `tests/fixtures/BlazorServer/BlazorServer.csproj`, `tests/fixtures/BlazorWasm/BlazorWasm.csproj`, and `tests/fixtures/Shared/Shared.csproj` for legacy Server, standalone WebAssembly and a shared referenced Razor class library.
- [x] T023 [US4] [Plan:4.1] Add `tests/fixtures/BlazorWebAppStatic/BlazorWebAppStatic.csproj`, `tests/fixtures/BlazorWebAppServer/BlazorWebAppServer.csproj`, `tests/fixtures/BlazorWebAppWasm/BlazorWebAppWasm.csproj` and `tests/fixtures/BlazorWebAppAuto/BlazorWebAppAuto.csproj`; include each model's required project/client layout and source-only registration evidence.
- [x] T024 [US4] [Plan:4.1] Add `tests/fixtures/BlazorWebAppMixed/BlazorWebAppMixed.csproj` with component/route overrides, global/inherited boundaries and a `@rendermode` edge case; add `tests/fixtures/README.md` documenting expected model and evidence for every fixture.
- [x] T025 [US4] [Plan:4.1] Add `tests/AutodocNet.E2E/AutodocNet.E2E.csproj` and `tests/AutodocNet.E2E/FixtureTests.cs` to install the packed tool, invoke it against each fixture, assert model-specific output and serve generated HTML offline; no fixture application is built or executed by the generator.

#### 4.2 [Plan item] Browser and CLI black-box acceptance

- **Requirements**: REQ-003, REQ-006, REQ-007, REQ-009, REQ-010, REQ-011
- **Design inputs**: Tool package and rendering fixture inventory.
- **Description**: Validate CLI install/run without a network service, then open static output in a real browser with remote networking blocked. Test all model fixtures and the simple Server acceptance path, including graph selection, guide navigation, search, and broken asset detection.
- [x] T026 [US4] [Plan:4.2] Add `tests/AutodocNet.Browser/AutodocNet.Browser.csproj` and `tests/AutodocNet.Browser/SiteBrowserTests.cs` to test generated navigation, links, graph controls and local search in offline mode for each rendering fixture.
- [x] T027 [US4] [Plan:4.2] Add `tests/AutodocNet.E2E/ServerAcceptanceTests.cs` with assertions for the simple Server fixture: components, parameters/callbacks, layout, services/DI, route links, JS interop, referenced project and Markdown guide.

### Phase 5: Release readiness and documentation

#### 5.1 [Plan item] Document installation, usage and support boundaries

- **Requirements**: REQ-001, REQ-007, REQ-010, REQ-011, REQ-013
- **Design inputs**: CLI/config contract, scope and exclusions.
- **Description**: Explain global installation, command options and config, model coverage, offline hosting, reference traversal, diagnostics and limitations. Document that live preview, API hosting, theming, coverage reports, and compiled-application-DLL generation are not included.
- [x] T028 [Plan:5.1] Add `README.md` and `docs/usage.md` with global installation, sample commands, configuration, source safety, offline hosting, and troubleshooting.
- [x] T029 [P] [Plan:5.1] Add `docs/blazor-support.md` with rendering-model behavior, source limitations, fixture matrix, and known unsupported dynamic patterns; add `docs/releasing.md` for local pack/install and CI publication steps.

## Project Structure

```text
autodoc-net.slnx
Directory.Build.props
Directory.Packages.props
.github/workflows/ci.yml
README.md
docs/
  plans/plan.md
  plans/checkpoints/spec-to-plan.yaml
  plans/checkpoints/plan-to-tasks.yaml
  usage.md
  blazor-support.md
  releasing.md
src/
  AutodocNet.Cli/                   # Command, config, diagnostics
  AutodocNet.Core/                  # Project discovery, Razor/C# analysis, relationships
  AutodocNet.Renderer/              # Static HTML, guides, graph and search assets
tests/
  AutodocNet.Tests/                 # Unit and contract tests
  AutodocNet.E2E/                   # Packed-tool/fixture tests
  AutodocNet.Browser/               # Offline browser tests
  fixtures/                         # Source projects, no precompiled DLLs
    BlazorServer/
    BlazorWasm/
    Shared/
    BlazorWebAppStatic/
    BlazorWebAppServer/
    BlazorWebAppWasm/
    BlazorWebAppAuto/
    BlazorWebAppMixed/
```

## Testing Strategy

- **App type**: Offline static HTML generated by a CLI; target apps are Blazor source projects.
- **Critical journeys**: install and invoke global tool; discover/analyze solution references; generate and open static site offline; navigate graphs and search/guides; produce accurate render-mode documentation for all fixtures.
- **Fixture matrix**: Legacy Blazor Server (simple primary fixture); standalone Blazor WebAssembly; modern Blazor Web App static SSR; modern Interactive Server; modern Interactive WebAssembly; modern Interactive Auto; mixed-mode boundary fixture. All seven get end-to-end CLI-to-generated-site/browser tests. Modern WebAssembly/Auto fixtures include a client project and appropriate interactivity registration.
- **Test data**: Keep fixture source files in the repository, project reference graph explicit, and sample data small and deterministic. Bogus is optional for fixture-only fake data; do not require it unless a fixture benefits from it. Isolate outputs per test and clean only test-owned directories.
- **Offline enforcement**: Local package installation must not contact NuGet when using a pre-populated feed; after install, block outbound network access in E2E/browser tests, and assert no external asset requests. E2E tests should generate from fixture source without executing fixture entry points or invoking `dotnet build`/`dotnet run` on fixture projects. The acceptance test must not depend on a prior fixture build.
- **Environment**: .NET 10 SDK and runtime; Windows/macOS/Linux; locally cached Playwright browser for browser tests; no database, container, or hosted service required. If the browser is unavailable, unit/contract tests still run but browser/offline acceptance is marked not run, never passed.
- **Acceptance**: Every fixture generates successfully with expected component/route/mode, reference/DI evidence and offline navigation; simple Server fixture includes all listed content surfaces; no external browser requests; stable output on repeat runs; ambiguous input and unreadable project paths produce documented diagnostics/exit codes. Unit, E2E and browser suites must pass for v1.
- **Validation review**: Verify the packaged command rather than a project reference to the CLI; verify generated pages in a browser, not only snapshots; inspect no-build/no-network enforcement and `--help`/`--version`; verify no generated or compiled fixture artifacts are committed.

## Requirement Mapping

| REQ ID | Description | Plan Items | Implementation Evidence |
|--------|-------------|------------|------------------------|
| REQ-001 | Global tool and .NET 10 | 1.1, 5.1 | `AutodocNet.Cli.csproj`, `Program.cs`, README and packed-install CI |
| REQ-002 | Project + referenced projects | 1.2, 2.1 | `ProjectDiscovery.cs`, `Options.cs`, `ProjectDiscoveryTests.cs` |
| REQ-003 | Offline static interactive site | 1.2, 3.2, 3.3, 4.2 | `SiteGenerator.cs`, local assets, `SiteTests.cs`, `SiteBrowserTests.cs` |
| REQ-004 | Components and C# member details | 2.2, 3.1 | `RazorAnalyzer.cs`, `ComponentAnalyzer.cs`, `ComponentPages.cs`, `RazorAnalyzerTests.cs` |
| REQ-005 | DI/services, routes, interop, project references | 2.1, 2.2, 3.1 | `DependencyAnalyzer.cs`, `RouteAnalyzer.cs`, `ServicePages.cs`, `RoutePages.cs`, `ProjectPages.cs` |
| REQ-006 | Interactive dependency/architecture/component/routing graphs | 3.2, 4.2 | `GraphBuilder.cs`, `GraphPages.cs`, graph assets and browser tests |
| REQ-007 | Markdown guides | 3.3, 4.2, 5.1 | `MarkdownRenderer.cs`, guide configuration, `SiteTests.cs`, usage docs |
| REQ-008 | All Blazor hosting/render modes | 2.2, 3.1, 4.1 | `RenderModeAnalyzer.cs`, `RenderModeAnalyzerTests.cs`, fixture matrix |
| REQ-009 | End-to-end tests for all modes | 4.1, 4.2 | Seven E2E fixtures, `FixtureTests.cs`, `ServerAcceptanceTests.cs` |
| REQ-010 | Safe source-only/offline operation | 1.2, 2.1, 2.2, 3.1, 3.2, 3.3, 4.2, 5.1 | `ProjectDiscovery.cs`, diagnostics, offline browser tests and documentation |
| REQ-011 | CLI, package and user documentation | 1.1, 1.2, 4.2, 5.1 | Tool package, CLI tests, README, usage and releasing docs |
| REQ-012 | Maintainability and tests | 1.1, 1.2, 2.1, 2.2, 3.2, 3.3, 4.1 | Project boundaries, central dependencies, unit/contract, E2E and browser suites |
| REQ-013 | Deferred scope exclusions | 5.1 | README and usage docs explicitly list exclusions; no implementation tasks for them |

## Completion and open decisions

- **Confirmed**: `autodoc-net`; global .NET tool; minimum .NET 10; all rendering models and end-to-end fixtures; static site, interactive dependency graphs and diagrams, Markdown guides; no live edit/preview, API hosting, or compiled-DLL generation; coverage/theming can wait; fully offline; analyze referenced projects within the selected solution; simple Blazor Server app as primary acceptance fixture.
- **Recommended defaults (not separately approved)**: `autodoc` output; `autodoc.json`; package ID `autodoc-net`; README/docs discovery and explicit guide order; no AI-generated prose; no external project traversal; graph renderer selection and performance targets; Windows/macOS/Linux; MIT licensing and NuGet publication are not assumed. Confirm any of these before release if they conflict with project preferences.
- **Risk**: Razor parser APIs and MSBuild packaging may vary by .NET SDK. The first implementation phase must prove a .NET 10 compatible source-only approach, with a test that forbids project execution. Avoid assuming `MSBuildWorkspace` or Razor APIs are stable simply because the analyzer builds.
- **Non-goals**: Theming, test/documentation coverage, live edit/preview, API hosting, analyzing compiled application DLLs, dynamic reflection or project execution, external NuGet source traversal, AI-generated prose, and automatic publishing to a hosting service.
- **References**: [Compodoc repository](https://github.com/compodoc/compodoc), [Compodoc features](https://compodoc.app/guides/features.html), [Compodoc usage](https://compodoc.app/guides/usage.html), [Compodoc options](https://compodoc.app/guides/options.html), [Blazor render modes](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0), [.NET global tools](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools), [Roslyn SDK](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/).
