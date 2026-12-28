namespace AutodocNet.Core;

/// <summary>Discovers documentable Razor components in a project.</summary>
public static class ComponentAnalyzer
{
    /// <summary>Adds analyzed Razor components to the model, excluding non-routable underscore-prefixed files.</summary>
    /// <param name="project">Project whose source files are inspected.</param>
    /// <param name="model">Model to receive the components.</param>
    public static void Analyze(ProjectInfo project, DocumentationModel model)
    {
        foreach (var file in project.Sources.Where(p => p.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)))
        {
            var text = File.ReadAllText(file);
            var component = RazorAnalyzer.Analyze(file, text, project);
            if (component.Name.StartsWith('_') && !component.Routes.Any()) continue;
            model.Components.Add(component);
        }
    }
}
