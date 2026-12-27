using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AutodocNet.Core;

public static class DependencyAnalyzer
{
    public static void Analyze(string file, string text, ProjectInfo project, DocumentationModel model, SyntaxNode root)
    {
        var owner = model.Components.FirstOrDefault(c => c.Project == project.Id && (Path.GetFileNameWithoutExtension(c.Source.File) == Path.GetFileNameWithoutExtension(file) || c.Name == Path.GetFileNameWithoutExtension(file).Split('.')[0]));
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var call = invocation.Expression.ToString();
            var name = call.Split('.').Last().Split('<')[0];
            var arguments = invocation.ArgumentList.Arguments.Select(a => a.ToString()).ToList();
            var line = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            if (name is "AddSingleton" or "AddScoped" or "AddTransient" && arguments.Count == 0)
            {
                var generic = invocation.Expression as MemberAccessExpressionSyntax;
                var typeArguments = generic?.Name is GenericNameSyntax genericName ? genericName.TypeArgumentList.Arguments.Select(x => x.ToString()).ToList() : [];
                if (typeArguments.Count > 0)
                {
                    var service = Ensure(model, project, typeArguments[0], file, line);
                    var registration = $"{name}<{string.Join(", ", typeArguments)}>";
                    RazorAnalyzer.AddUnique(service.Registrations, registration);
                    if (typeArguments.Count > 1 && typeArguments[1] != typeArguments[0])
                    {
                        var implementation = Ensure(model, project, typeArguments[1], file, line);
                        GraphBuilder.Edge(model, service.Id, implementation.Id, "implementation", registration);
                    }
                }
            }
            if (name is "AddSingleton" or "AddScoped" or "AddTransient" && arguments.Count > 0)
            {
                var generic = (invocation.Expression as MemberAccessExpressionSyntax)?.Name as GenericNameSyntax;
                var explicitType = generic?.TypeArgumentList.Arguments.FirstOrDefault()?.ToString();
                if (explicitType is not null)
                {
                    var service = Ensure(model, project, explicitType, file, line);
                    RazorAnalyzer.AddUnique(service.Registrations, $"{name}<{explicitType}> (factory)");
                }
                else Diagnostics.Add(model, "DYNAMIC_DI", $"Factory registration cannot be resolved statically: {invocation}", file, line);
            }
            if (name is "InvokeAsync" or "InvokeVoidAsync" or "Invoke" or "InvokeVoid" or "ImportAsync")
            {
                var target = arguments.FirstOrDefault()?.Trim('"') ?? "";
                if (target.Length > 0 && target.StartsWith('"') == false)
                    model.Interop.Add(new InteropInfo { Project = project.Id, Owner = owner?.Name ?? Path.GetFileNameWithoutExtension(file), Kind = name, Target = target, Source = SourceLocations.At(file, line) });
                else Diagnostics.Add(model, "DYNAMIC_INTEROP", "JavaScript interop target is not a static string.", file, line);
            }
            if (name == "NavigateTo" && arguments.Count > 0)
            {
                var target = arguments[0].Trim('"');
                if (owner is not null && !target.Contains('"')) RazorAnalyzer.AddUnique(owner.Navigation, target);
            }
        }
        foreach (var declaration in root.DescendantNodes().OfType<PropertyDeclarationSyntax>().Where(p => p.AttributeLists.ToString().Contains("Inject")))
        {
            var type = declaration.Type.ToString();
            var service = Ensure(model, project, type, file, declaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
            if (owner is not null) { RazorAnalyzer.AddUnique(owner.Injects, type); RazorAnalyzer.AddUnique(service.Consumers, owner.Name); GraphBuilder.Edge(model, owner.Id, service.Id, "injection", "Inject property"); }
        }
        foreach (var constructor in root.DescendantNodes().OfType<ConstructorDeclarationSyntax>())
        {
            var consumer = constructor.Parent is TypeDeclarationSyntax type ? type.Identifier.ValueText : Path.GetFileNameWithoutExtension(file);
            foreach (var parameter in constructor.ParameterList.Parameters)
            {
                var parameterType = parameter.Type?.ToString() ?? "";
                if (parameterType.Length == 0) continue;
                var service = Ensure(model, project, parameterType, file, parameter.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                RazorAnalyzer.AddUnique(service.Consumers, consumer);
                GraphBuilder.Edge(model, "service:" + project.Name + ":" + consumer, service.Id, "injection", "Constructor parameter");
            }
        }
        if (file.EndsWith(".razor", StringComparison.OrdinalIgnoreCase))
            foreach (Match match in Regex.Matches(text, @"(?:InvokeAsync|InvokeVoidAsync|Invoke|InvokeVoid|ImportAsync)\s*(?:<[^>]+>)?\s*\(\s*""([^""]+)"""))
            {
                var line = text[..match.Index].Count(c => c == '\n') + 1;
                model.Interop.Add(new InteropInfo { Project = project.Id, Owner = owner?.Name ?? Path.GetFileNameWithoutExtension(file), Kind = match.Value.Split('(')[0].Trim(), Target = match.Groups[1].Value, Source = SourceLocations.At(file, line) });
            }
    }

    public static ServiceInfo Ensure(DocumentationModel model, ProjectInfo project, string name, string file, int line)
    {
        var shortName = name.Split('.').Last().Split('<')[0];
        var existing = model.Services.FirstOrDefault(s => s.Name == shortName && (s.Project == project.Id || s.Project == ""));
        if (existing is not null) return existing;
        var service = new ServiceInfo { Id = $"service:{project.Name}:{shortName}", Name = shortName, Project = project.Id, Source = SourceLocations.At(file, line) };
        model.Services.Add(service);
        return service;
    }
}
