# GitHub Copilot Instructions

## Project

autodoc-net is a .NET command-line tool that analyzes Blazor source projects and generates offline static HTML documentation. It is inspired by Compodoc’s workflow, not an Angular tool or a copy of Compodoc.

## How to work

1. Inspect the affected project, relevant code path, nearby implementations, and tests before changing code.
2. Read applicable guidance in `.github/instructions/`. Use a skill in `.github/skills/` when its workflow materially applies.
3. Extend established patterns. Avoid unrelated refactoring and competing implementations.
4. Follow repository conventions unless they conflict with security, data integrity, or a documented product requirement; explain material deviations.

## Architecture and implementation

- Keep the product boundaries clear:
  - `AutodocNet.Cli` parses options and configuration, coordinates generation, and reports diagnostics.
  - `AutodocNet.Core` discovers source projects and analyzes C#, Razor, and Markdown into a `DocumentationModel`.
  - `AutodocNet.Renderer` turns that model into a static, offline HTML site and assets.
- Preserve the flow: CLI → Core analysis → `DocumentationModel` → Renderer. Renderer depends on Core. Keep rendering out of analyzers and source parsing out of page builders.
- Core analyzes source; it does not build or run the documented application. Project discovery approximates MSBuild file inclusion, and analysis can be incomplete. Represent findings as source-derived evidence, distinguish inferences, and report unresolved cases with diagnostics rather than implying runtime certainty.
- Preserve analyzer ordering in `DocumentationAnalyzer`: components are discovered before C# enrichment; relationships and routes are built after entities are collected. When adding documented concepts, update the model and downstream consumers as needed.
- For analysis changes, start with the relevant analyzer in `AutodocNet.Core`. For presentation changes, start with the relevant page in `AutodocNet.Renderer/Pages`; use `SiteContext` for links, URLs, and guide assets.
- Keep generated output deterministic. Preserve established sorting, stable identifiers and URLs, and ownership-manifest behavior.
- Treat output-path validation and symbolic-link checks as safety boundaries. `--clean` intentionally deletes all contents of the output directory.
- Avoid introducing CQRS/MediatR, repositories, EF Core, hosted services, queues, distributed state, or dependency-injection frameworks unless a concrete requirement justifies them. This is a local CLI generator, not a hosted, stateful application.
- Follow the target framework, language version, nullable settings, analyzers, and formatting configured by `Directory.Build.props`, `Directory.Packages.props`, and `.editorconfig`. Prefer focused changes over new abstractions.
- Keep asynchronous behavior proportional to the operation. Do not mechanically convert the existing synchronous pipeline or wrap I/O in `Task.Run`.

## Required workflows

- For architecture, feature, design, refactoring, roadmap, or approach planning, use `.github/skills/grilling/SKILL.md` before producing a plan. Inspect the repository first, save repository plans under `docs/plans/`, and do not implement unless asked. Respect explicit opt-out; report if the skill is unavailable.
- Do not use Grill-Me for routine coding or straightforward explanations.
- For code review or implementation, use a matching skill from `.github/skills/` when it materially applies. Use `.github/skills/caveman/SKILL.md` for concise technical communication.

## Completion

- Build affected projects and run the smallest relevant test suites where practical.
- Use `AutodocNet.Tests` for focused analysis, rendering, and CLI behavior; `AutodocNet.E2E` for packaged-tool workflows; and `AutodocNet.Browser` for generated-page and browser-interaction behavior.
- Review the diff and update directly related documentation when behavior or limitations change.
- Report exactly what checks ran and their results. Do not claim unverified functionality or unrun checks passed.

## Detailed guidance

Path-specific rules live in `.github/instructions/`, including C#, Blazor, accessibility, security, testing, and Azure DevOps guidance. Follow the relevant files without duplicating them here.