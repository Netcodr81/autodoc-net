using System.Text;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Renders a route's target, parameters, navigation, and relationships.</summary>
internal static class RoutePages
{
    internal static string Render(SiteContext site, RouteInfo route)
    {
        var from = site.Url(route.Id)!;
        var text = new StringBuilder("<dl><dt>Template</dt><dd><code>" + SiteContext.H(route.Template) + "</code></dd><dt>Component</dt><dd>");
        text.Append(site.Link(route.Component, from)).Append("</dd><dt>Project</dt><dd>").Append(site.Link(route.Project, from))
            .Append("</dd>").Append(Html.Value("Render mode", route.RenderMode)).Append("</dl>").Append(Html.Source(route.Source));
        text.Append("<h2>Parameters</h2>").Append(site.List(route.Parameters, from));
        text.Append("<h2>Navigation</h2>");
        var links = site.Model.Components.Where(x => x.Navigation.Contains(route.Template, StringComparer.Ordinal) || x.Navigation.Contains(route.Id, StringComparer.Ordinal))
            .Select(x => x.Id);
        text.Append(site.List(links, from));
        text.Append("<h2>Relationships</h2>").Append(Html.Relationships(site, from, route.Id));
        return Html.Layout(site, from, route.Template, text.ToString());
    }
}
