using System.Text.RegularExpressions;

namespace AutodocNet.Core;

public static class RouteAnalyzer
{
    public static void Analyze(DocumentationModel model)
    {
        foreach (var component in model.Components)
        {
            foreach (var route in component.Routes)
            {
                var info = new RouteInfo { Id = $"route:{component.Project.Replace("project:", "")}:{route}", Template = route, Component = component.Id, Project = component.Project, RenderMode = component.EffectiveRenderMode, Source = component.Source };
                foreach (Match parameter in Regex.Matches(route, @"\{([^}:]+)(?::[^}]+)?\}")) info.Parameters.Add(parameter.Groups[1].Value.TrimStart('*'));
                if (!model.Routes.Any(r => r.Id == info.Id)) model.Routes.Add(info);
            }
        }
        foreach (var component in model.Components)
        {
            foreach (var usage in component.Usages)
            {
                var target = model.Components.FirstOrDefault(c => c.Name == usage || c.Name == usage.Split('.').Last());
                if (target is not null) GraphBuilder.Edge(model, component.Id, target.Id, "component", usage);
                else Diagnostics.Add(model, "UNKNOWN_COMPONENT", $"Component usage could not be resolved: {usage}", component.Source.File, component.Source.Line);
            }
            if (component.Layout.Length > 0)
            {
                var target = model.Components.FirstOrDefault(c => c.Name == component.Layout || c.Name == component.Layout.Split('.').Last());
                if (target is not null) GraphBuilder.Edge(model, component.Id, target.Id, "layout", component.Layout);
            }
            foreach (var target in component.Navigation)
            {
                var route = model.Routes.FirstOrDefault(r => r.Template.Equals(target, StringComparison.OrdinalIgnoreCase));
                if (route is not null) GraphBuilder.Edge(model, component.Id, route.Id, "navigation", target);
                else if (target.StartsWith('/') || target.StartsWith('#')) Diagnostics.Add(model, "UNKNOWN_ROUTE", $"Navigation target not found in source: {target}", component.Source.File, component.Source.Line);
            }
        }
    }
}
