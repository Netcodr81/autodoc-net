namespace AutodocNet.Core;

public static class ComponentAnalyzer
{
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
