# Usage

```bash
autodoc-net [options]
```

| Option | Description |
|--------|-------------|
| `--project <file>` | Select a `.csproj`. Without it, the tool selects an unambiguous project in the current directory or solution. |
| `--solution <file>` | Select a `.sln` or `.slnx`; referenced projects in that solution are traversed recursively. |
| `--output <folder>` | Output folder; default `./autodoc`. |
| `--config <file>` | JSON configuration; default auto-discovery is `autodoc.json` in the current directory. |
| `--name <title>` | Site title. |
| `--docs <glob>` | Markdown discovery glob, repeatable; defaults to `README.md` and `docs/**/*.md`. |
| `--exclude <glob>` | Guide exclusion glob, repeatable. |
| `--verbose` | Include extra diagnostics. |
| `--clean`, `--empty`, `--empty-output` | Empty the output directory before writing. Deletes all contents, including unrelated files. Default: `false`. |
| `--help`, `-h` | Show command help. |
| `--version`, `-V` | Show package version. |

CLI options override configuration; configuration overrides defaults. Paths in config are relative to its directory. Example:

```json
{
  "title": "My Blazor App",
  "output": "autodoc",
  "docs": ["README.md", "docs/**/*.md"],
  "exclude": ["**/bin/**", "**/obj/**"],
  "guides": [
    { "title": "Overview", "path": "README.md" },
    { "title": "Architecture", "path": "docs/architecture.md" }
  ]
}
```

The root README is shown first; other discovered guides are sorted by relative path. Explicit guide entries override titles/order. Relative guide links and images are preserved when resolvable; external links remain links but are never fetched. Unsafe raw HTML and dangerous URL schemes are not rendered.

## Exit codes and diagnostics

| Code | Meaning |
|------|---------|
| `0` | Generation succeeded; warnings may still be printed. |
| `1` | Generation failed (for example, an output I/O failure). |
| `2` | Invalid options/configuration or ambiguous selection. |
| `3` | Unsupported/unreadable project or solution. |

Unknown component, route, and dynamic DI/JS interop relationships are surfaced as diagnostics rather than guessed. Explicitly choose `--project` when more than one project is found. The generator does not execute, build, restore, or inspect compiled application DLLs. By default, existing unrelated files and stale generated files are preserved; if a generated filename already exists and is not generator-owned, generation refuses to overwrite it. Use `--clean` to empty the entire output directory, including unrelated files, before regenerating it. The source root and its ancestors cannot be selected as the output directory.

## Offline hosting

All assets and search data are bundled locally. For best browser behavior, serve the generated folder over localhost; `file://` navigation also works when supported by the browser. No network requests are required after installation.
