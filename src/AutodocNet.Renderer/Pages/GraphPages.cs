using System.Text;
using System.Text.Json;
using AutodocNet.Core;

namespace AutodocNet.Renderer.Pages;

/// <summary>Builds graph data and an accessible text alternative for each graph view.</summary>
internal static class GraphPages
{
    internal static readonly string[] Kinds = ["architecture", "components", "routes", "dependencies"];
    private sealed record Node(string Id, string Label, string Type, string? Url);
    private sealed record Edge(string From, string To, string Kind, string Evidence, bool Inferred);

    internal static string Title(string kind) => kind switch
    {
        "architecture" => "Architecture graph",
        "components" => "Component graph",
        "routes" => "Route graph",
        "dependencies" => "Dependency graph",
        _ => "Graph"
    };

    internal static string Render(SiteContext site, string kind, string? path = null)
    {
        var from = path ?? "graphs/" + kind + ".html";
        var (nodes, edges) = Build(site, kind);
        var data = JsonSerializer.Serialize(new { nodes = nodes.Select(x => new { id = x.Id, label = x.Label, type = x.Type, url = x.Url is null ? null : SiteGenerator.Relative(from, x.Url) }), edges = edges.Select(x => new { from = x.From, to = x.To, kind = x.Kind, evidence = x.Evidence, inferred = x.Inferred }) });
        var text = new StringBuilder("<p>Explore relationships; solid lines are confirmed and dashed lines are inferred. Select a node for details.</p><div class=\"graph-controls\" aria-label=\"Graph controls\"><button type=\"button\" data-graph=\"zoom-in\">Zoom in</button><button type=\"button\" data-graph=\"zoom-out\">Zoom out</button><button type=\"button\" data-graph=\"reset\">Reset view</button><label><input type=\"checkbox\" id=\"graph-inferred\" checked> Show inferred</label><label for=\"graph-filter\">Filter by type</label><select id=\"graph-filter\"><option value=\"all\">All types</option><option value=\"project\">Projects</option><option value=\"component\">Components</option><option value=\"service\">Services</option><option value=\"route\">Routes</option><option value=\"external\">External / unknown</option></select></div><div class=\"graph-layout\"><svg id=\"graph\" class=\"graph\" role=\"img\" aria-label=\"" + SiteContext.H(Title(kind)) + "\" tabindex=\"0\" viewBox=\"0 0 1000 650\"><title>" + SiteContext.H(Title(kind)) + "</title><desc>Interactive graph. Use plus and minus to zoom, arrow keys to pan, and Tab to focus linked nodes. A text alternative follows.</desc><defs><marker id=\"arrow\" markerWidth=\"9\" markerHeight=\"7\" refX=\"8\" refY=\"3.5\" orient=\"auto\"><path d=\"M0,0 L9,3.5 L0,7 Z\" fill=\"#536479\"></path></marker></defs><g id=\"graph-viewport\"></g></svg><aside class=\"graph-details\"><h2>Selection</h2><p id=\"graph-selection\" aria-live=\"polite\">Select a node to see its details.</p></aside></div><div class=\"legend\"><span><i class=\"confirmed\"></i> Confirmed</span><span><i class=\"inferred\"></i> Inferred</span><span>Unresolved items are marked external / unknown.</span></div><h2>Text alternative</h2><h3>Nodes</h3><ul>");
        foreach (var node in nodes)
            text.Append("<li>").Append(node.Url is null ? SiteContext.H(node.Label) : "<a href=\"" + SiteContext.Attr(SiteGenerator.Relative(from, node.Url)) + "\">" + SiteContext.H(node.Label) + "</a>").Append(" (").Append(SiteContext.H(node.Type)).Append(")</li>");
        text.Append("</ul><h3>Relationships</h3><ul>");
        foreach (var edge in edges)
        {
            var a = nodes.First(x => x.Id == edge.From);
            var b = nodes.First(x => x.Id == edge.To);
            text.Append("<li>").Append(SiteContext.H(a.Label)).Append(" → ").Append(SiteContext.H(b.Label)).Append(" — ").Append(SiteContext.H(edge.Kind))
                .Append(edge.Inferred ? " (inferred)" : " (confirmed)").Append(" ").Append(SiteContext.H(edge.Evidence)).Append("</li>");
        }
        text.Append("</ul><script type=\"application/json\" id=\"graph-data\">").Append(data.Replace("<", "\\u003C").Replace(">", "\\u003E").Replace("&", "\\u0026")).Append("</script>");
        return Html.Layout(site, from, Title(kind), text.ToString());
    }

    private static (List<Node>, List<Edge>) Build(SiteContext site, string kind)
    {
        var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
        var edges = new List<Edge>();
        void Node(string id, string? type = null, string? label = null)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            var entry = site.Entry(id);
            if (entry is not null) { nodes.TryAdd(entry.Id, new(entry.Id, entry.Name, entry.Type, entry.Url)); return; }
            if (nodes.ContainsKey(id)) return;
            nodes.Add(id, new(id, label ?? id, type ?? "external", null));
        }
        void Edge(string from, string to, string edgeKind, string evidence, bool inferred)
        {
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to)) return;
            from = site.Entry(from)?.Id ?? from;
            to = site.Entry(to)?.Id ?? to;
            if (!nodes.ContainsKey(from)) Node(from);
            if (!nodes.ContainsKey(to)) Node(to);
            if (!edges.Any(x => x.From == from && x.To == to && x.Kind == edgeKind && x.Inferred == inferred))
                edges.Add(new(from, to, edgeKind, evidence, inferred));
        }
        if (kind is "architecture" or "dependencies")
            foreach (var item in site.Projects) Node(item.Id);
        if (kind is "architecture" or "components" or "dependencies")
            foreach (var item in site.Components) Node(item.Id);
        if (kind is "architecture" or "dependencies")
            foreach (var item in site.Services) Node(item.Id);
        if (kind is "routes")
            foreach (var item in site.Routes) Node(item.Id);
        if (kind is "routes")
            foreach (var component in site.Model.Components.Where(x => x.Routes.Count > 0 || x.Navigation.Count > 0))
                Node(component.Id);
        // Each graph selects relevant relationship kinds while retaining unresolved endpoints as external nodes.
        foreach (var item in site.Model.Relationships.OrderBy(x => x.From, StringComparer.Ordinal).ThenBy(x => x.To, StringComparer.Ordinal).ThenBy(x => x.Kind, StringComparer.Ordinal))
        {
            var edgeKind = item.Kind.ToLowerInvariant();
            var fromType = site.Entry(item.From)?.Type;
            var toType = site.Entry(item.To)?.Type;
            if (kind == "architecture" && (edgeKind.Contains("project") || edgeKind.Contains("reference") || edgeKind.Contains("hosting") || edgeKind.Contains("architecture") || edgeKind.Contains("contains") || edgeKind.Contains("dependency")))
                Edge(item.From, item.To, item.Kind, item.Evidence, item.Inferred);
            if (kind == "components" && (edgeKind.Contains("component") || edgeKind.Contains("usage") || edgeKind.Contains("layout") || edgeKind.Contains("hierarchy") || edgeKind.Contains("render") || edgeKind.Contains("inherits") || edgeKind.Contains("uses") || (fromType == "component" && toType == "component")))
                Edge(item.From, item.To, item.Kind, item.Evidence, item.Inferred);
            if (kind == "routes" && (edgeKind.Contains("route") || edgeKind.Contains("navigation") || edgeKind.Contains("navigate") || fromType == "route" || toType == "route"))
                Edge(item.From, item.To, item.Kind, item.Evidence, item.Inferred);
            if (kind == "dependencies" && (edgeKind.Contains("dependency") || edgeKind.Contains("reference") || edgeKind.Contains("inject") || edgeKind.Contains("service") || edgeKind.Contains("registration") || edgeKind.Contains("consumer") || edgeKind.Contains("project") || fromType == "service" || toType == "service"))
                Edge(item.From, item.To, item.Kind, item.Evidence, item.Inferred);
        }
        if (kind is "architecture" or "dependencies")
            foreach (var project in site.Model.Projects)
            {
                foreach (var reference in project.References) Edge(project.Id, reference, "project-reference", project.Path, false);
                foreach (var reference in project.ExternalReferences) Edge(project.Id, reference, "external-reference", project.Path, false);
                if (kind == "architecture")
                {
                    foreach (var component in site.Model.Components.Where(x => x.Project == project.Id || x.Project == project.Name)) Edge(project.Id, component.Id, "contains-component", component.Source.File, false);
                    foreach (var service in site.Model.Services.Where(x => x.Project == project.Id || x.Project == project.Name)) Edge(project.Id, service.Id, "contains-service", service.Source.File, false);
                }
            }
        if (kind == "dependencies")
            foreach (var component in site.Model.Components)
                foreach (var inject in component.Injects) Edge(component.Id, inject, "injects", component.Source.File, false);
        if (kind == "components")
            foreach (var component in site.Model.Components)
            {
                foreach (var usage in component.Usages) Edge(component.Id, usage, "uses-component", component.Source.File, false);
                if (!string.IsNullOrWhiteSpace(component.Layout)) Edge(component.Id, component.Layout, "layout", component.Source.File, false);
            }
        if (kind == "routes")
        {
            foreach (var route in site.Model.Routes)
                if (!string.IsNullOrWhiteSpace(route.Component)) Edge(route.Id, route.Component, "route-component", route.Source.File, false);
            foreach (var component in site.Model.Components)
                foreach (var navigation in component.Navigation) Edge(component.Id, navigation, "navigation", component.Source.File, false);
        }
        return (nodes.Values.OrderBy(x => x.Type, StringComparer.Ordinal).ThenBy(x => x.Id, StringComparer.Ordinal).ToList(), edges.OrderBy(x => x.From, StringComparer.Ordinal).ThenBy(x => x.To, StringComparer.Ordinal).ThenBy(x => x.Kind, StringComparer.Ordinal).ToList());
    }
}
