using Microsoft.CodeAnalysis.CSharp;

namespace AutodocNet.Core;

/// <summary>Coordinates source discovery, analysis, and model construction without building the projects.</summary>
public static class DocumentationAnalyzer
{
    /// <summary>Analyzes the selected project and its eligible references.</summary>
    /// <param name="options">Project selection and command-line overrides.</param>
    /// <param name="config">Optional configuration for the title and guides.</param>
    /// <returns>A model containing the discovered entities and diagnostics.</returns>
    public static DocumentationModel Analyze(AnalysisOptions options, DocumentationConfig? config = null)
    {
        config ??= new DocumentationConfig();
        var model = new DocumentationModel { Title = options.Name ?? config.Title ?? "Project documentation" };
        var (selected, root) = ProjectDiscovery.Discover(options, model);
        if (model.Title == "Project documentation") model.Title = selected.Name;
        // Discover components before enriching them with C# and dependency information.
        foreach (var project in model.Projects) ComponentAnalyzer.Analyze(project, model);
        foreach (var project in model.Projects) CSharpAnalyzer.Analyze(project, model);
        foreach (var project in model.Projects)
        {
            foreach (var file in project.Sources.Where(p => p.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)))
                DependencyAnalyzer.Analyze(file, File.ReadAllText(file), project, model, CSharpSyntaxTree.ParseText("").GetRoot());
            RenderModeAnalyzer.Analyze(project, model);
        }
        // Routes and graph edges depend on entities collected across all projects.
        GraphBuilder.Build(model);
        RouteAnalyzer.Analyze(model);
        GuideDiscovery.Discover(model, root, options, config);
        model.Components.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Id, b.Id));
        model.Services.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Id, b.Id));
        model.Routes.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Id, b.Id));
        model.Relationships.Sort((a, b) => StringComparer.Ordinal.Compare(a.From + a.To + a.Kind, b.From + b.To + b.Kind));
        model.Diagnostics.Sort((a, b) => StringComparer.Ordinal.Compare(a.Source.File + a.Source.Line + a.Code, b.Source.File + b.Source.Line + b.Code));
        return model;
    }
}
