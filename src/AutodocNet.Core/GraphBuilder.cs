namespace AutodocNet.Core;

/// <summary>Builds directed relationships between source-derived entities.</summary>
public static class GraphBuilder
{
    /// <summary>Adds an edge unless its endpoints are empty or the same directed edge and kind already exist.</summary>
    /// <param name="model">Model receiving the relationship.</param>
    /// <param name="from">Source entity identifier.</param>
    /// <param name="to">Destination entity identifier.</param>
    /// <param name="kind">Relationship kind.</param>
    /// <param name="evidence">Source evidence for the relationship.</param>
    /// <param name="inferred">Whether the relationship is inferred.</param>
    public static void Edge(DocumentationModel model, string from, string to, string kind, string evidence, bool inferred = false)
    {
        if (from.Length == 0 || to.Length == 0 || model.Relationships.Any(r => r.From == from && r.To == to && r.Kind == kind)) return;
        model.Relationships.Add(new Relationship { From = from, To = to, Kind = kind, Evidence = evidence, Inferred = inferred });
    }

    /// <summary>Adds project, containment, and component injection edges to the model.</summary>
    /// <param name="model">Model whose existing entities supply the relationships.</param>
    public static void Build(DocumentationModel model)
    {
        foreach (var project in model.Projects)
        {
            foreach (var reference in project.References)
            {
                var target = model.Projects.FirstOrDefault(p => p.Path == reference);
                if (target is not null) Edge(model, project.Id, target.Id, "project", reference);
            }
            foreach (var component in model.Components.Where(c => c.Project == project.Id))
            {
                Edge(model, project.Id, component.Id, "contains", "Source project");
                foreach (var injection in component.Injects)
                {
                    var target = model.Services.FirstOrDefault(s => s.Name == injection.Split('.').Last() && (s.Project == project.Id || s.Project == ""));
                    if (target is null) target = DependencyAnalyzer.Ensure(model, project, injection, component.Source.File, component.Source.Line);
                    RazorAnalyzer.AddUnique(target.Consumers, component.Name);
                    Edge(model, component.Id, target.Id, "injection", injection);
                }
            }
        }
    }
}
