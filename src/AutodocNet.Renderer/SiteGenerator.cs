using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AutodocNet.Core;
using AutodocNet.Renderer.Pages;

namespace AutodocNet.Renderer;

/// <summary>Writes an offline static documentation site from an analyzed model.</summary>
public static class SiteGenerator
{
    /// <summary>Generates the site, preserving unowned files unless cleaning is explicitly requested.</summary>
    /// <param name="model">Analyzed documentation model.</param>
    /// <param name="output">Destination directory.</param>
    /// <param name="clean">Whether to delete all existing contents of the destination before writing.</param>
    /// <exception cref="AutodocException">The output path is unsafe or conflicts with an unowned file.</exception>
    public static void Generate(DocumentationModel model, string output, bool clean = false)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(output);
        var root = Path.GetFullPath(output);
        if (Path.EndsInDirectorySeparator(root) || root.EndsWith(Path.AltDirectorySeparatorChar))
            root = Path.TrimEndingDirectorySeparator(root);
        if (Path.GetPathRoot(root) == root)
            throw new AutodocException("The output must not be a filesystem root.");
        if (Path.GetFileName(root) is "." or "..")
            throw new AutodocException("Unsafe output directory.");
        if (!string.IsNullOrWhiteSpace(model.Root))
        {
            var source = Path.GetFullPath(model.Root);
            if (SamePath(root, source) || IsWithin(root, source))
                throw new AutodocException("The output must not be the source root or an ancestor of it.");
        }
        if (Directory.Exists(root) && (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new AutodocException("The output directory must not be a symbolic link.");
        var ancestor = Path.GetDirectoryName(root);
        while (ancestor is not null)
        {
            if (Directory.Exists(ancestor) && (File.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0)
                throw new AutodocException("The output directory must not have a symbolic-link ancestor.");
            ancestor = Path.GetDirectoryName(ancestor);
        }
        if (File.Exists(root))
            throw new AutodocException("The output path is an existing file.");
        var manifest = clean ? null : ReadManifest(root);

        var site = new SiteContext(model);
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        void Add(string path, string content) => files.Add(path, new UTF8Encoding(false).GetBytes(content));
        foreach (var guide in model.Guides.OrderBy(x => x.Id, StringComparer.Ordinal))
            if (site.GuideUrl(guide) is { } guideUrl) Add(guideUrl, IndexPages.Guide(site, guide));
        Add("index.html", IndexPages.Overview(site));
        Add("components/index.html", IndexPages.List(site, "Components", "components", site.Components));
        Add("services/index.html", IndexPages.List(site, "Services", "services", site.Services));
        Add("routes/index.html", IndexPages.List(site, "Routes", "routes", site.Routes));
        Add("projects/index.html", IndexPages.List(site, "Projects", "projects", site.Projects));
        Add("guides/index.html", IndexPages.Guides(site));
        Add("diagnostics.html", IndexPages.Diagnostics(site));
        Add("interop.html", IndexPages.Interop(site));
        Add("graphs/index.html", GraphPages.Render(site, "architecture"));
        Add("graph.html", GraphPages.Render(site, "architecture", "graph.html"));
        Add("dependency-graph.html", GraphPages.Render(site, "dependencies", "dependency-graph.html"));
        Add("graphs/dependency.html", GraphPages.Render(site, "dependencies", "graphs/dependency.html"));
        foreach (var kind in GraphPages.Kinds)
            Add($"graphs/{kind}.html", GraphPages.Render(site, kind));
        foreach (var item in model.Components.OrderBy(x => x.Id, StringComparer.Ordinal))
            if (site.Url(item.Id) is { } url) Add(url, ComponentPages.Render(site, item));
        foreach (var item in model.Services.OrderBy(x => x.Id, StringComparer.Ordinal))
            if (site.Url(item.Id) is { } url) Add(url, ServicePages.Render(site, item));
        foreach (var item in model.Routes.OrderBy(x => x.Id, StringComparer.Ordinal))
            if (site.Url(item.Id) is { } url) Add(url, RoutePages.Render(site, item));
        foreach (var item in model.Projects.OrderBy(x => x.Id, StringComparer.Ordinal))
            if (site.Url(item.Id) is { } url) Add(url, ProjectPages.Render(site, item));
        foreach (var asset in site.Assets.OrderBy(x => x.Key, StringComparer.Ordinal))
            files.Add(asset.Key, asset.Value);
        foreach (var asset in new[] { "site.css", "graph.js", "search.js" })
            files.Add($"assets/{asset}", Resource(asset));
        Add("assets/search-index.js", IndexPages.Search(site));

        var owned = files.Keys.Order(StringComparer.Ordinal).ToList();
        owned.Add(".autodoc-manifest.json");
        owned.Add("manifest.json");
        var manifestJson = JsonSerializer.Serialize(new { version = 1, files = owned.Order(StringComparer.Ordinal).ToArray() }, new JsonSerializerOptions { WriteIndented = true }) + "\n";
        Add(".autodoc-manifest.json", manifestJson);
        Add("manifest.json", manifestJson);
        // Without cleaning, validate all planned writes before writing, using the previous manifest as ownership evidence.
        if (!clean)
            foreach (var file in files.Keys.Order(StringComparer.Ordinal))
            {
                var target = SafeTarget(root, file);
                if (File.Exists(target) && (manifest is null || !manifest.Contains(file, StringComparer.Ordinal)) &&
                    file is not (".autodoc-manifest.json" or "manifest.json"))
                    throw new AutodocException("Refusing to overwrite a file not owned by the generator: " + file);
            }
        if (clean && Directory.Exists(root))
            foreach (var entry in Directory.EnumerateFileSystemEntries(root).Order(StringComparer.Ordinal))
                DeleteOutputEntry(entry);
        foreach (var file in files.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var target = SafeTarget(root, file.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, file.Value);
        }
    }

    private static void DeleteOutputEntry(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.Directory) != 0)
        {
            if ((attributes & FileAttributes.ReparsePoint) != 0) Directory.Delete(path);
            else
            {
                foreach (var entry in Directory.EnumerateFileSystemEntries(path).Order(StringComparer.Ordinal))
                    DeleteOutputEntry(entry);
                Directory.Delete(path);
            }
        }
        else File.Delete(path);
    }

    internal static string Relative(string from, string to)
    {
        var origin = from.Split('/').SkipLast(1).ToArray();
        var destination = to.Split('/');
        var common = 0;
        while (common < origin.Length && common < destination.Length - 1 && origin[common] == destination[common]) common++;
        return string.Concat(Enumerable.Repeat("../", origin.Length - common)) + string.Join("/", destination.Skip(common));
    }

    internal static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    internal static bool IsWithin(string parent, string child)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var prefix = Path.TrimEndingDirectorySeparator(parent) + Path.DirectorySeparatorChar;
        return child.StartsWith(prefix, comparison);
    }

    internal static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes)[..12].ToLowerInvariant();
    }

    private static byte[] Resource(string name)
    {
        var assembly = typeof(SiteGenerator).Assembly;
        var resource = assembly.GetManifestResourceNames().Single(x => x.EndsWith(".assets." + name, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    // Validate every path component as well as containment so existing symlinks cannot redirect a write.
    private static string SafeTarget(string root, string path)
    {
        if (path.Length == 0 || path.Contains('\\') || path.StartsWith('/') || path.Split('/').Any(x => x is "" or "." or ".." || x.Contains(':')))
            throw new AutodocException("Unsafe generator-owned path: " + path);
        var target = Path.GetFullPath(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)));
        if (!IsWithin(root, target))
            throw new AutodocException("Generator path escapes the output directory.");
        var current = root;
        foreach (var part in path.Split('/'))
        {
            current = Path.Combine(current, part);
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new AutodocException("Refusing to follow a symbolic link: " + path);
            if (Directory.Exists(current) && part == path.Split('/')[^1])
                throw new AutodocException("A generated file conflicts with a directory: " + path);
        }
        return target;
    }

    private static string[]? ReadManifest(string root)
    {
        foreach (var name in new[] { ".autodoc-manifest.json", "manifest.json" })
        {
            var path = Path.Combine(root, name);
            if (!File.Exists(path)) continue;
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new AutodocException("Refusing to follow a manifest symbolic link.");
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                if (document.RootElement.TryGetProperty("version", out var version) && version.GetInt32() == 1 &&
                    document.RootElement.TryGetProperty("files", out var files) && files.ValueKind == JsonValueKind.Array)
                {
                    var result = files.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
                    foreach (var item in result) SafeTarget(root, item);
                    return result;
                }
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
            {
                throw new AutodocException("The generator manifest is invalid. " + e.Message);
            }
        }
        return null;
    }
}
