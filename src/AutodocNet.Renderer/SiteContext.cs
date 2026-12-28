using System.Net;
using System.Text;
using AutodocNet.Core;

namespace AutodocNet.Renderer;

internal sealed record SiteEntry(string Id, string Name, string Type, string Url, string? Description = null);

/// <summary>Indexes site entities and resolves generated links and source assets.</summary>
internal sealed class SiteContext
{
    internal DocumentationModel Model { get; }
    internal List<SiteEntry> Projects { get; } = [];
    internal List<SiteEntry> Components { get; } = [];
    internal List<SiteEntry> Services { get; } = [];
    internal List<SiteEntry> Routes { get; } = [];
    internal List<SiteEntry> Guides { get; } = [];
    internal Dictionary<string, byte[]> Assets { get; } = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SiteEntry> ids = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<SiteEntry>> names = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> guides = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);

    internal SiteContext(DocumentationModel model)
    {
        Model = model;
        Add(model.Projects.Select(x => (x.Id, x.Name, "project", x.Path, x.Name, x.Id, "projects")).ToArray());
        Add(model.Components.Select(x => (x.Id, x.Name, "component", x.Summary, x.Name, x.Project, "components")).ToArray());
        Add(model.Services.Select(x => (x.Id, x.Name, "service", x.Summary, x.Name, x.Project, "services")).ToArray());
        Add(model.Routes.Select(x => (x.Id, x.Template, "route", x.Component, x.Template, x.Project, "routes")).ToArray());
        foreach (var guide in model.Guides.OrderBy(x => x.Order).ThenBy(x => x.Id, StringComparer.Ordinal))
        {
            var key = string.IsNullOrWhiteSpace(guide.Id) ? guide.Path : guide.Id;
            var file = "guides/" + Slug(string.IsNullOrWhiteSpace(guide.Title) ? key : guide.Title) + ".html";
            if (!paths.Add(file)) file = "guides/" + Slug(key) + "-" + SiteGenerator.Hash(key) + ".html";
            paths.Add(file);
            var entry = new SiteEntry(key, guide.Title, "guide", file);
            Guides.Add(entry);
            if (!string.IsNullOrWhiteSpace(guide.Id)) ids.TryAdd(guide.Id, entry);
            if (!string.IsNullOrWhiteSpace(guide.Path))
            {
                guides.TryAdd(Normalize(guide.Path), file);
                if (!string.IsNullOrWhiteSpace(Model.Root))
                {
                    var root = Path.GetFullPath(Model.Root);
                    var full = Path.GetFullPath(guide.Path, root);
                    if (SiteGenerator.IsWithin(root, full) || SiteGenerator.SamePath(root, full))
                        guides.TryAdd(Normalize(Path.GetRelativePath(root, full)), file);
                }
            }
        }
    }

    private void Add((string Id, string Name, string Type, string Description, string Key, string Scope, string Folder)[] input)
    {
        // Scope duplicate names by project, then hash remaining collisions for deterministic URLs.
        var counts = input.GroupBy(x => Slug(x.Key), StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.Count(), StringComparer.OrdinalIgnoreCase);
        foreach (var item in input.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(item.Id) || ids.ContainsKey(item.Id)) continue;
            var key = Slug(item.Key);
            if (key == "index") key = "item-index";
            if (counts[Slug(item.Key)] > 1 && !string.IsNullOrWhiteSpace(item.Scope))
                key = Slug(item.Scope.Replace("project:", "")) + "-" + key;
            var file = $"{item.Folder}/{key}.html";
            if (!paths.Add(file)) file = $"{item.Folder}/{key}-{SiteGenerator.Hash(item.Id)}.html";
            paths.Add(file);
            var entry = new SiteEntry(item.Id, item.Name, item.Type, file, item.Description);
            ids.Add(item.Id, entry);
            switch (item.Type) { case "project": Projects.Add(entry); break; case "component": Components.Add(entry); break; case "service": Services.Add(entry); break; case "route": Routes.Add(entry); break; }
            Register(item.Name, entry);
            Register(item.Id, entry);
            if (item.Type == "component" || item.Type == "service")
            {
                var shortName = item.Name.Split('.').Last();
                Register(shortName, entry);
                Register(item.Scope + ":" + item.Name, entry);
            }
            if (item.Type == "project") Register(Path.GetFileNameWithoutExtension(item.Description ?? ""), entry);
        }
    }

    private void Register(string key, SiteEntry entry)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        if (!names.TryGetValue(key, out var list)) names[key] = list = [];
        if (!list.Contains(entry)) list.Add(entry);
    }

    internal string? Url(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (ids.TryGetValue(value, out var exact)) return exact.Url;
        if (names.TryGetValue(value, out var list) && list.Count == 1) return list[0].Url;
        if (value.Contains('/') || value.Contains('\\'))
        {
            var normalized = value.Replace('\\', '/');
            if (names.TryGetValue(Path.GetFileNameWithoutExtension(normalized), out var files) && files.Count == 1) return files[0].Url;
        }
        return null;
    }

    internal SiteEntry? Entry(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (ids.TryGetValue(value, out var exact)) return exact;
        if (names.TryGetValue(value, out var list) && list.Count == 1) return list[0];
        return null;
    }

    internal string? GuideUrl(Guide guide)
    {
        if (!string.IsNullOrWhiteSpace(guide.Id) && ids.TryGetValue(guide.Id, out var entry)) return entry.Url;
        return Guides.FirstOrDefault(x => x.Id == (string.IsNullOrWhiteSpace(guide.Id) ? guide.Path : guide.Id))?.Url;
    }

    internal string? GuideByPath(string path)
    {
        var normalized = Normalize(path);
        if (guides.TryGetValue(normalized, out var direct)) return direct;
        if (!string.IsNullOrWhiteSpace(Model.Root))
        {
            var root = Path.GetFullPath(Model.Root);
            var absolute = Path.GetFullPath(path, root);
            if (SiteGenerator.IsWithin(root, absolute) && guides.TryGetValue(Normalize(Path.GetRelativePath(root, absolute)), out var relative)) return relative;
        }
        return null;
    }

    internal string? Asset(string path)
    {
        if (string.IsNullOrWhiteSpace(Model.Root) || string.IsNullOrWhiteSpace(path)) return null;
        var root = Path.GetFullPath(Model.Root);
        var full = Path.GetFullPath(path, root);
        if (!SiteGenerator.IsWithin(root, full) || !File.Exists(full)) return null;
        // Reject symlinks anywhere between an asset and the source root.
        var current = full;
        while (!SiteGenerator.SamePath(current, root))
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return null;
            current = Path.GetDirectoryName(current)!;
        }
        var relative = Path.GetRelativePath(root, full).Replace('\\', '/');
        var segments = relative.Split('/').Select(SafeSegment);
        var output = "assets/content/" + string.Join("/", segments);
        if (Assets.TryGetValue(output, out var existing))
        {
            var data = File.ReadAllBytes(full);
            if (!existing.AsSpan().SequenceEqual(data)) return null;
        }
        else Assets.Add(output, File.ReadAllBytes(full));
        return output;
    }

    internal static string Normalize(string value) => value.Replace('\\', '/').TrimStart('/');
    internal static string Slug(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "item";
        var name = value.Replace('\\', '/');
        var route = name.StartsWith("route:", StringComparison.Ordinal) || name.StartsWith('/');
        if (!route) name = name.Split('/').LastOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? value;
        if (name.StartsWith("project:", StringComparison.Ordinal)) name = name[8..];
        if (name.StartsWith("component:", StringComparison.Ordinal)) name = name[(name.LastIndexOf(':') + 1)..];
        if (name.StartsWith("service:", StringComparison.Ordinal)) name = name[(name.LastIndexOf(':') + 1)..];
        if (name.StartsWith("route:", StringComparison.Ordinal))
        {
            var first = name.IndexOf(':', 6);
            name = first >= 0 ? name[(first + 1)..] : name[6..];
        }
        if (route && string.IsNullOrWhiteSpace(name.Trim('/'))) return "root";
        var builder = new StringBuilder();
        foreach (var c in name)
        {
            if (char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.') builder.Append(c);
            else if (c is '/' or '\\' or ':' or ' ' or '{' or '}') builder.Append('-');
            else builder.Append('-').Append(((int)c).ToString("x4"));
        }
        var result = builder.ToString().Trim('-', '.');
        return string.IsNullOrWhiteSpace(result) ? "item-" + SiteGenerator.Hash(value) : result;
    }

    internal static string SafeSegment(string value)
    {
        if (value is "." or "..") return "-";
        if (value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-')) return value;
        var clean = new string(value.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-' ? c : '-').ToArray());
        return clean + "-" + SiteGenerator.Hash(value);
    }

    internal static string H(string? value) => WebUtility.HtmlEncode(value ?? "");
    internal static string Attr(string? value) => WebUtility.HtmlEncode(value ?? "");
    internal string Link(string? value, string from, string? label = null)
    {
        var url = Url(value);
        return url is null ? H(label ?? value) : $"<a href=\"{Attr(SiteGenerator.Relative(from, url))}\">{H(label ?? Entry(value)?.Name ?? value)}</a>";
    }
    internal string List(IEnumerable<string> values, string from)
    {
        var entries = values.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(x => "<li>" + Link(x, from) + "</li>").ToArray();
        return entries.Length == 0 ? "<p class=\"muted\">None recorded.</p>" : "<ul>" + string.Join("", entries) + "</ul>";
    }
}
