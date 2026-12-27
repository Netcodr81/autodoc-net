namespace AutodocNet.Core;

public static class GraphBuilder
{
    public static void Edge(DocumentationModel model, string from, string to, string kind, string evidence, bool inferred = false)
    {
        if (from.Length == 0 || to.Length == 0 || model.Relationships.Any(r => r.From == from && r.To == to && r.Kind == kind)) return;
        model.Relationships.Add(new Relationship { From = from, To = to, Kind = kind, Evidence = evidence, Inferred = inferred });
    }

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
