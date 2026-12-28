using System.Text;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Renders component metadata, members, dependencies, and relationships.</summary>
internal static class ComponentPages
{
    internal static string Render(SiteContext site, ComponentInfo component)
    {
        var from = site.Url(component.Id)!;
        var text = new StringBuilder(Html.Text(component.Summary));
        text.Append("<dl>").Append(Html.Value("Namespace", component.Namespace)).Append("<dt>Project</dt><dd>").Append(site.Link(component.Project, from))
            .Append("</dd>").Append(Html.Value("Explicit render mode", component.ExplicitRenderMode)).Append(Html.Value("Effective render mode", component.EffectiveRenderMode))
            .Append(Html.Value("Mode evidence", component.ModeEvidence)).Append("<dt>Layout</dt><dd>").Append(site.Link(component.Layout, from))
            .Append("</dd><dt>Base class</dt><dd>").Append(site.Link(component.BaseClass, from)).Append("</dd></dl>").Append(Html.Source(component.Source));
        text.Append("<h2>Members, parameters and callbacks</h2>").Append(Html.Members(component.Members));
        text.Append("<h2>Routes</h2>").Append(site.List(component.Routes, from));
        text.Append("<h2>Usages</h2>").Append(site.List(component.Usages, from));
        text.Append("<h2>Injected services</h2>").Append(site.List(component.Injects, from));
        text.Append("<h2>Navigation</h2>").Append(site.List(component.Navigation, from));
        text.Append("<h2>Relationships</h2>").Append(Html.Relationships(site, from, component.Id));
        text.Append("<h2>JavaScript interop</h2>").Append(ProjectPages.Interop(site, from, site.Model.Interop.Where(x => x.Owner == component.Id || x.Owner == component.Name)));
        return Html.Layout(site, from, component.Name, text.ToString());
    }
}
