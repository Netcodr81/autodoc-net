namespace AutodocNet.Core;

/// <summary>Infers hosting models and component render modes from project source.</summary>
public static class RenderModeAnalyzer
{
    /// <summary>Updates the project's hosting model and its components' effective modes and evidence.</summary>
    /// <param name="project">Project whose source and hosting model are inspected.</param>
    /// <param name="model">Model containing the project's components and references.</param>
    public static void Analyze(ProjectInfo project, DocumentationModel model)
    {
        var text = string.Join("\n", project.Sources.Where(p => p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).Select(File.ReadAllText));
        var projectText = File.ReadAllText(project.Path);
        if (text.Contains("AddServerSideBlazor") || projectText.Contains("Microsoft.NET.Sdk.Web") && text.Contains("MapBlazorHub"))
            project.HostingModel = "Blazor Server";
        else if (projectText.Contains("Microsoft.NET.Sdk.BlazorWebAssembly") || text.Contains("WebAssemblyHostBuilder"))
            project.HostingModel = "Standalone WebAssembly";
        else if (text.Contains("AddRazorComponents") || text.Contains("MapRazorComponents"))
            project.HostingModel = "Blazor Web App";
        else if (project.Sources.Any(p => p.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)))
            project.HostingModel = "Razor class library";
        foreach (var component in model.Components.Where(c => c.Project == project.Id))
        {
            if (component.ModeEvidence.StartsWith("Explicit instance", StringComparison.Ordinal)) continue;
            if (component.ExplicitRenderMode.Length > 0)
            {
                component.EffectiveRenderMode = component.ExplicitRenderMode;
                component.ModeEvidence = "Explicit component directive or attribute";
            }
            else if (project.HostingModel is "Blazor Server") { component.EffectiveRenderMode = "Interactive Server"; component.ModeEvidence = "Legacy Blazor Server hosting"; }
            else if (project.HostingModel is "Standalone WebAssembly") { component.EffectiveRenderMode = "Standalone WebAssembly"; component.ModeEvidence = "Standalone WebAssembly hosting"; }
            else if (project.HostingModel is "Blazor Web App")
            {
                component.EffectiveRenderMode = "Static SSR";
                component.ModeEvidence = "Default Blazor Web App mode; no explicit render mode";
            }
            else { component.EffectiveRenderMode = "Unknown"; component.ModeEvidence = "Hosting model not determined from source"; }
        }
        // Apply App and Routes defaults, then explicit instance boundaries and parent evidence.
        if (project.HostingModel == "Blazor Web App")
        {
            var app = model.Components.FirstOrDefault(c => c.Project == project.Id && c.Name.Equals("App", StringComparison.OrdinalIgnoreCase));
            var globalMode = app?.ExplicitRenderMode ?? "";
            if (globalMode.Length > 0)
                foreach (var component in model.Components.Where(c => c.Project == project.Id && c.ExplicitRenderMode.Length == 0))
                { component.EffectiveRenderMode = globalMode; component.ModeEvidence = "Inherited from App render mode"; }
            var root = model.Components.FirstOrDefault(c => c.Project == project.Id && c.Name.Equals("Routes", StringComparison.OrdinalIgnoreCase));
            if (root?.ExplicitRenderMode.Length > 0)
                foreach (var component in model.Components.Where(c => c.Project == project.Id && c.Routes.Count > 0 && c.ExplicitRenderMode.Length == 0))
                { component.EffectiveRenderMode = root.ExplicitRenderMode; component.ModeEvidence = "Inherited from Routes render mode"; }
            foreach (var owner in model.Components.Where(c => c.Project == project.Id))
                foreach (var usage in owner.UsageModes)
                {
                    var target = model.Components.FirstOrDefault(c => c.Project == project.Id && c.Name == usage.Key)
                        ?? model.Components.FirstOrDefault(c => c.Name == usage.Key && project.References.Any(reference => model.Projects.Any(p => p.Id == c.Project && p.Path == reference)));
                    if (target is not null && target.ExplicitRenderMode.Length == 0)
                    {
                        target.EffectiveRenderMode = usage.Value;
                        target.ModeEvidence = $"Explicit instance render mode in {owner.Name}";
                        if (owner.UsageModeDetails.TryGetValue(usage.Key, out var detail) && detail.Contains("prerender", StringComparison.OrdinalIgnoreCase))
                            target.ModeEvidence += ": " + detail;
                    }
                    if (owner.Name == "App" && target?.Name == "Routes")
                        foreach (var component in model.Components.Where(c => c.Project == project.Id && c.Routes.Count > 0 && c.ExplicitRenderMode.Length == 0))
                        { component.EffectiveRenderMode = usage.Value; component.ModeEvidence = "Inherited from Routes instance in App"; }
                }
            foreach (var component in model.Components.Where(c => c.Project == project.Id))
            {
                if (component.Routes.Count == 0 || component.ExplicitRenderMode.Length > 0) continue;
                var parent = model.Components.FirstOrDefault(c => c.Project == project.Id && c.Usages.Contains(component.Name, StringComparer.OrdinalIgnoreCase) && c.ExplicitRenderMode.Length > 0);
                if (parent is not null) { component.EffectiveRenderMode = parent.ExplicitRenderMode; component.ModeEvidence = $"Inherited from {parent.Name}"; }
            }
        }
    }
}
