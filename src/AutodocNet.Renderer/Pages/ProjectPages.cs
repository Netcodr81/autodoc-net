using System.Text;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Renders project details and shared JavaScript interop tables.</summary>
internal static class ProjectPages
{
    internal static string Render(SiteContext site, ProjectInfo project)
    {
        var from = site.Url(project.Id)!;
        var text = new StringBuilder("<dl>");
        text.Append(Html.Value("Path", project.Path)).Append(Html.Value("Hosting model", project.HostingModel)).Append("</dl>");
        text.Append("<h2>Project references</h2>").Append(site.List(project.References, from));
        text.Append("<h2>External references</h2>").Append(site.List(project.ExternalReferences, from));
        text.Append("<h2>Sources</h2>").Append(site.List(project.Sources, from));
        text.Append("<h2>Components</h2>").Append(site.List(site.Model.Components.Where(x => x.Project == project.Id || x.Project == project.Name).Select(x => x.Id), from));
        text.Append("<h2>Services</h2>").Append(site.List(site.Model.Services.Where(x => x.Project == project.Id || x.Project == project.Name).Select(x => x.Id), from));
        text.Append("<h2>Routes</h2>").Append(site.List(site.Model.Routes.Where(x => x.Project == project.Id || x.Project == project.Name).Select(x => x.Id), from));
        text.Append("<h2>JavaScript interop</h2>").Append(Interop(site, from, site.Model.Interop.Where(x => x.Project == project.Id || x.Project == project.Name)));
        text.Append("<h2>Relationships</h2>").Append(Html.Relationships(site, from, project.Id));
        return Html.Layout(site, from, project.Name, text.ToString());
    }

    internal static string Interop(SiteContext site, string from, IEnumerable<InteropInfo> items)
    {
        var entries = items.OrderBy(x => x.Owner, StringComparer.Ordinal).ThenBy(x => x.Target, StringComparer.Ordinal).ToArray();
        if (entries.Length == 0) return "<p class=\"muted\">No JavaScript interop recorded.</p>";
        var text = new StringBuilder("<table><thead><tr><th>Owner</th><th>Kind</th><th>Target</th><th>Source</th></tr></thead><tbody>");
        foreach (var item in entries)
            text.Append("<tr><td>").Append(site.Link(item.Owner, from)).Append("</td><td>").Append(SiteContext.H(item.Kind)).Append("</td><td><code>")
                .Append(SiteContext.H(item.Target)).Append("</code></td><td>").Append(Html.Source(item.Source)).Append("</td></tr>");
        return text.Append("</tbody></table>").ToString();
    }
}
