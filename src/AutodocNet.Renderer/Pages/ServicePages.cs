using System.Text;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Renders service registrations, consumers, members, and relationships.</summary>
internal static class ServicePages
{
    internal static string Render(SiteContext site, ServiceInfo service)
    {
        var from = site.Url(service.Id)!;
        var text = new StringBuilder(Html.Text(service.Summary));
        text.Append("<dl><dt>Project</dt><dd>").Append(site.Link(service.Project, from)).Append("</dd></dl>").Append(Html.Source(service.Source));
        text.Append("<h2>Registrations</h2>").Append(site.List(service.Registrations, from));
        text.Append("<h2>Consumers</h2>").Append(site.List(service.Consumers, from));
        text.Append("<h2>Members</h2>").Append(Html.Members(service.Members));
        text.Append("<h2>Relationships</h2>").Append(Html.Relationships(site, from, service.Id));
        return Html.Layout(site, from, service.Name, text.ToString());
    }
}
