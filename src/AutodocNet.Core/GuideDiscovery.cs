namespace AutodocNet.Core;

/// <summary>Discovers and loads Markdown guides for the documentation model.</summary>
public static class GuideDiscovery
{
    /// <summary>Combines explicitly configured guides with matching files under the source root.</summary>
    /// <param name="model">Model receiving guides and diagnostics.</param>
    /// <param name="root">Root directory used to resolve guide paths and globs.</param>
    /// <param name="options">Command-line inclusion and exclusion overrides.</param>
    /// <param name="config">Configured guide paths and glob patterns.</param>
    public static void Discover(DocumentationModel model, string root, AnalysisOptions options, DocumentationConfig config)
    {
        var discovered = new Dictionary<string, string>(ProjectDiscovery.Paths);
        var patterns = options.Docs.Count > 0 ? options.Docs : config.Docs.Count > 0 ? config.Docs : ["README.md", "docs/**/*.md"];
        var exclusions = options.Exclude.Concat(config.Exclude).Concat(["**/bin/**", "**/obj/**", "**/autodoc/**", "**/node_modules/**", "**/.git/**"]).ToList();
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(p => p.EndsWith(".md", StringComparison.OrdinalIgnoreCase)))
        {
            var relative = ProjectDiscovery.Relative(root, file);
            if (exclusions.Any(p => Glob.Match(p, relative)) || !patterns.Any(p => Glob.Match(p, relative))) continue;
            discovered[relative] = file;
        }
        // Keep explicit guide order and titles; append only discovered files not already configured.
        var guides = config.Guides.Select(g => (g.Title, g.Path)).ToList();
        foreach (var entry in discovered.OrderBy(p => p.Key.Equals("README.md", StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
            if (!guides.Any(g => ProjectDiscovery.Paths.Equals(Path.GetFullPath(g.Path, root), entry.Value))) guides.Add((Path.GetFileNameWithoutExtension(entry.Key), entry.Key));
        var order = 0;
        foreach (var (title, path) in guides)
        {
            var file = Path.GetFullPath(path, root);
            if (!File.Exists(file)) { Diagnostics.Add(model, "GUIDE_MISSING", $"Guide not found: {path}", file); continue; }
            var relative = ProjectDiscovery.Relative(root, file);
            var id = "guide:" + relative;
            if (model.Guides.Any(g => ProjectDiscovery.Paths.Equals(g.Id, id))) continue;
            model.Guides.Add(new Guide { Id = id, Title = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(file) : title, Path = relative, Body = File.ReadAllText(file), Order = order++ });
        }
    }
}
