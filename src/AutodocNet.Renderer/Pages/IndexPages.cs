using System.Text;
using System.Text.Json;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Renders overview, listing, guide, diagnostic, interop, and search content.</summary>
internal static class IndexPages
{
    internal static string Overview(SiteContext site)
    {
        var text = new StringBuilder("<p>Explore projects, Razor components, services, routes and guides generated from source.</p><h2>Documentation</h2><ul>");
        foreach (var (name, list) in new[] { ("Projects", site.Projects), ("Components", site.Components), ("Services", site.Services), ("Routes", site.Routes), ("Guides", site.Guides) })
            text.Append("<li><a href=\"").Append(name.ToLowerInvariant()).Append("/index.html\">").Append(name).Append("</a> (").Append(list.Count).Append(")</li>");
        text.Append("</ul><h2>Graphs</h2><ul>");
        foreach (var kind in GraphPages.Kinds) text.Append("<li><a href=\"graphs/").Append(kind).Append(".html\">").Append(GraphPages.Title(kind)).Append("</a></li>");
        text.Append("</ul><h2>Diagnostics</h2><p>").Append(site.Model.Diagnostics.Count).Append(" diagnostic(s). <a href=\"diagnostics.html\">View diagnostics</a>.</p>");
        return Html.Layout(site, "index.html", site.Model.Title, text.ToString());
    }

    internal static string List(SiteContext site, string title, string folder, List<SiteEntry> entries)
    {
        var text = new StringBuilder("<p>Browse all documented " + SiteContext.H(title.ToLowerInvariant()) + ".</p><ul>");
        foreach (var entry in folder == "guides" ? entries.AsEnumerable() : entries.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Id, StringComparer.Ordinal))
            text.Append("<li>").Append(site.Link(entry.Id, folder + "/index.html")).Append(" <span class=\"muted\">").Append(SiteContext.H(entry.Description)).Append("</span></li>");
        text.Append("</ul>");
        return Html.Layout(site, folder + "/index.html", title, text.ToString());
    }

    internal static string Guides(SiteContext site) => List(site, "Guides", "guides", site.Guides);

    internal static string Guide(SiteContext site, Guide guide)
    {
        var html = MarkdownRenderer.Render(guide.Body, site, guide);
        return Html.Layout(site, site.GuideUrl(guide)!, guide.Title, "<p class=\"source\">" + SiteContext.H(guide.Path) + "</p><article class=\"markdown\">" + html + "</article>");
    }

    internal static string Diagnostics(SiteContext site)
    {
        var text = new StringBuilder("<ul>");
        foreach (var diagnostic in site.Model.Diagnostics.OrderBy(x => x.Severity, StringComparer.Ordinal).ThenBy(x => x.Code, StringComparer.Ordinal).ThenBy(x => x.Message, StringComparer.Ordinal))
            text.Append("<li><strong>").Append(SiteContext.H(diagnostic.Severity)).Append("</strong> <code>").Append(SiteContext.H(diagnostic.Code))
                .Append("</code> ").Append(SiteContext.H(diagnostic.Message)).Append(Html.Source(diagnostic.Source)).Append("</li>");
        return Html.Layout(site, "diagnostics.html", "Diagnostics", text.Append("</ul>").ToString());
    }

    internal static string Interop(SiteContext site) => Html.Layout(site, "interop.html", "JavaScript interop", ProjectPages.Interop(site, "interop.html", site.Model.Interop));

    internal static string Search(SiteContext site)
    {
        var entries = site.Projects.Concat(site.Components).Concat(site.Services).Concat(site.Routes).Concat(site.Guides)
            .OrderBy(x => x.Type, StringComparer.Ordinal).ThenBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => new { title = x.Name, type = x.Type, url = x.Url, text = x.Description ?? "" });
        return "window.AUTODOC_SEARCH = " + JsonSerializer.Serialize(entries) + ";\n";
    }
}
