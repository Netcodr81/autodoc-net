using System.Text;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Renders the shared page layout and reusable HTML fragments.</summary>
internal static class Html
{
    internal static string Layout(SiteContext site, string from, string title, string content)
    {
        static string Nav(string current, string target, string title) =>
            $"<li><a href=\"{SiteContext.Attr(SiteGenerator.Relative(current, target))}\"{(current == target ? " aria-current=\"page\"" : "")}>{SiteContext.H(title)}</a></li>";
        var nav = new StringBuilder("<nav aria-label=\"Site\"><ul>");
        nav.Append(Nav(from, "index.html", "Overview"));
        nav.Append(Nav(from, "projects/index.html", "Projects"));
        nav.Append(Nav(from, "components/index.html", "Components"));
        nav.Append(Nav(from, "services/index.html", "Services"));
        nav.Append(Nav(from, "routes/index.html", "Routes"));
        nav.Append(Nav(from, "graphs/architecture.html", "Architecture graph"));
        nav.Append(Nav(from, "graphs/components.html", "Component graph"));
        nav.Append(Nav(from, "graphs/routes.html", "Route graph"));
        nav.Append(Nav(from, "graphs/dependencies.html", "Dependency graph"));
        nav.Append(Nav(from, "guides/index.html", "Guides"));
        nav.Append(Nav(from, "interop.html", "JavaScript interop"));
        nav.Append(Nav(from, "diagnostics.html", "Diagnostics"));
        nav.Append("</ul>");
        if (site.Guides.Count > 0)
        {
            nav.Append("<h2>Guide pages</h2><ul>");
            foreach (var guide in site.Guides) nav.Append(Nav(from, guide.Url, guide.Name));
            nav.Append("</ul>");
        }
        nav.Append("</nav>");
        return "<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>" +
            SiteContext.H(title) + " | " + SiteContext.H(site.Model.Title) + "</title><link rel=\"stylesheet\" href=\"" +
            SiteContext.Attr(SiteGenerator.Relative(from, "assets/site.css")) + "\"></head><body><a class=\"skip\" href=\"#main\">Skip to content</a><header><a class=\"brand\" href=\"" +
            SiteContext.Attr(SiteGenerator.Relative(from, "index.html")) + "\">" + SiteContext.H(site.Model.Title) + "</a><div class=\"search\"><label for=\"site-search\">Search documentation</label><input id=\"site-search\" type=\"search\" placeholder=\"Search…\" autocomplete=\"off\" aria-controls=\"search-results\"><ul id=\"search-results\" aria-label=\"Search results\" hidden></ul></div></header><div class=\"shell\"><aside>" +
            nav + "</aside><main id=\"main\" tabindex=\"-1\"><h1>" + SiteContext.H(title) + "</h1>" + content +
            "</main></div><footer>Generated documentation · Static and offline</footer><script src=\"" +
            SiteContext.Attr(SiteGenerator.Relative(from, "assets/search-index.js")) + "\" defer></script><script src=\"" +
            SiteContext.Attr(SiteGenerator.Relative(from, "assets/search.js")) + "\" defer></script>" +
            (from.StartsWith("graphs/", StringComparison.Ordinal) || from is "graph.html" or "dependency-graph.html" ? "<script src=\"" + SiteContext.Attr(SiteGenerator.Relative(from, "assets/graph.js")) + "\" defer></script>" : "") +
            "</body></html>\n";
    }

    internal static string Text(string? value) => "<p>" + SiteContext.H(value) + "</p>";
    internal static string Value(string label, string? value) => "<dt>" + SiteContext.H(label) + "</dt><dd>" + SiteContext.H(value) + "</dd>";
    internal static string Source(SourceLocation? source)
    {
        if (source is null || string.IsNullOrWhiteSpace(source.File)) return "<p class=\"muted\">No source location recorded.</p>";
        return "<p class=\"source\">Source: <code>" + SiteContext.H(source.File) + (source.Line > 0 ? ":" + source.Line : "") + "</code></p>";
    }
    internal static string Members(IEnumerable<MemberInfo> members)
    {
        var list = members.OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
        if (list.Length == 0) return "<p class=\"muted\">No members recorded.</p>";
        var text = new StringBuilder("<table><thead><tr><th>Member</th><th>Signature</th><th>Details</th><th>Source</th></tr></thead><tbody>");
        foreach (var member in list)
        {
            var flags = new List<string>();
            if (member.Public) flags.Add("Public");
            if (member.Parameter) flags.Add("Parameter");
            if (member.Cascading) flags.Add("Cascading");
            if (member.Callback) flags.Add("Callback / event");
            if (!string.IsNullOrWhiteSpace(member.Kind)) flags.Add(member.Kind);
            if (!string.IsNullOrWhiteSpace(member.Type)) flags.Add(member.Type);
            text.Append("<tr><td>").Append(SiteContext.H(member.Name)).Append("</td><td><code>").Append(SiteContext.H(member.Signature)).Append("</code></td><td>")
                .Append(SiteContext.H(member.Summary)).Append("<br>").Append(SiteContext.H(string.Join(", ", flags))).Append("</td><td>").Append(Source(member.Source)).Append("</td></tr>");
        }
        return text.Append("</tbody></table>").ToString();
    }
    internal static string Relationships(SiteContext site, string from, string id)
    {
        var relationships = site.Model.Relationships.Where(x => x.From == id || x.To == id).OrderBy(x => x.Kind, StringComparer.Ordinal).ThenBy(x => x.From, StringComparer.Ordinal).ThenBy(x => x.To, StringComparer.Ordinal);
        var items = relationships.Select(x => "<li>" + site.Link(x.From, from) + " → " + site.Link(x.To, from) + " <strong>" + SiteContext.H(x.Kind) + "</strong> " + (x.Inferred ? "<span class=\"badge inferred\">Inferred</span>" : "<span class=\"badge\">Confirmed</span>") + " " + SiteContext.H(x.Evidence) + "</li>").ToArray();
        return items.Length == 0 ? "<p class=\"muted\">No relationships recorded.</p>" : "<ul>" + string.Join("", items) + "</ul>";
    }
}
