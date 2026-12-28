using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AutodocNet.Core;

/// <summary>Extracts component, service, and dependency information from C# syntax.</summary>
public static class CSharpAnalyzer
{
    /// <summary>Analyzes the project's C# files and adds or enriches entities in the model.</summary>
    /// <param name="project">Project whose C# sources are inspected.</param>
    /// <param name="model">Model to update with the extracted information.</param>
    public static void Analyze(ProjectInfo project, DocumentationModel model)
    {
        foreach (var file in project.Sources.Where(p => p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            var text = File.ReadAllText(file);
            var tree = CSharpSyntaxTree.ParseText(text, path: file);
            var root = tree.GetRoot();
            foreach (var type in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                var namespaceName = type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault()?.Name.ToString() ?? project.Name;
                var name = type.Identifier.ValueText;
                var component = model.Components.FirstOrDefault(c => c.Project == project.Id && c.Name == name);
                if (component is null && (type.BaseList?.Types.Any(t => t.ToString().Contains("ComponentBase") || t.ToString().Contains("Component")) == true
                    || type.AttributeLists.ToString().Contains("Route")))
                {
                    component = new ComponentInfo { Id = $"component:{project.Name}:{name}", Name = name, Namespace = namespaceName, Project = project.Id, Source = SourceLocations.At(file, type.GetLocation().GetLineSpan().StartLinePosition.Line + 1) };
                    model.Components.Add(component);
                }
                if (component is not null)
                {
                    component.Namespace = namespaceName;
                    component.BaseClass = type.BaseList?.Types.FirstOrDefault()?.ToString() ?? component.BaseClass;
                    ReadSummary(component, type);
                    ReadMembers(component.Members, type, file);
                    foreach (var route in type.AttributeLists.SelectMany(a => a.Attributes).Where(a => a.Name.ToString().Contains("Route")))
                    {
                        var argument = route.ArgumentList?.Arguments.FirstOrDefault()?.ToString().Trim('"');
                        if (argument is not null) RazorAnalyzer.AddUnique(component.Routes, argument);
                    }
                    foreach (var property in type.Members.OfType<PropertyDeclarationSyntax>().Where(p => p.AttributeLists.ToString().Contains("Inject")))
                        RazorAnalyzer.AddUnique(component.Injects, property.Type.ToString());
                    foreach (var mode in type.AttributeLists.SelectMany(a => a.Attributes).Where(a => a.Name.ToString().Contains("RenderMode")))
                    {
                        var value = mode.ArgumentList?.Arguments.FirstOrDefault()?.Expression.ToString() ?? "";
                        var found = Regex.Match(value, @"(?:typeof\s*\(\s*)?([\w.]+)");
                        if (found.Success) component.ExplicitRenderMode = RazorAnalyzer.NormalizeMode(found.Groups[1].Value);
                    }
                }
                else if (type is ClassDeclarationSyntax && type.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)) && !name.EndsWith("Program", StringComparison.Ordinal) && !type.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword)))
                {
                    var service = model.Services.FirstOrDefault(s => s.Project == project.Id && s.Name == name);
                    if (service is null)
                    {
                        service = new ServiceInfo { Id = $"service:{project.Name}:{name}", Name = name, Project = project.Id, Source = SourceLocations.At(file, type.GetLocation().GetLineSpan().StartLinePosition.Line + 1) };
                        model.Services.Add(service);
                    }
                    service.Summary = XmlSummary(type);
                    ReadMembers(service.Members, type, file);
                }
            }
            DependencyAnalyzer.Analyze(file, text, project, model, root);
        }
    }

    /// <summary>Applies a type's XML summary to a component when a summary is present.</summary>
    /// <param name="component">Component to update.</param>
    /// <param name="type">C# type declaration containing the documentation.</param>
    public static void ReadSummary(ComponentInfo component, TypeDeclarationSyntax type)
    {
        var summary = XmlSummary(type);
        if (summary.Length > 0) component.Summary = summary;
    }

    /// <summary>Extracts supported members from a type, merging members with matching names.</summary>
    /// <param name="target">Member collection to update.</param>
    /// <param name="type">Type declaration to inspect.</param>
    /// <param name="file">Source file recorded for each member.</param>
    /// <param name="lineOffset">Line offset for code extracted from a Razor block.</param>
    /// <param name="columnOffset">Column offset of the extracted block; currently not applied to locations.</param>
    public static void ReadMembers(List<MemberInfo> target, TypeDeclarationSyntax type, string file, int lineOffset = 0, int columnOffset = 0)
    {
        foreach (var member in type.Members)
        {
            var attributes = member.AttributeLists.SelectMany(a => a.Attributes).Select(a => a.Name.ToString()).ToList();
            var kind = "";
            string name;
            string valueType;
            switch (member)
            {
                case PropertyDeclarationSyntax property: name = property.Identifier.ValueText; valueType = property.Type.ToString(); kind = "property"; break;
                case FieldDeclarationSyntax field: name = string.Join(", ", field.Declaration.Variables.Select(v => v.Identifier.ValueText)); valueType = field.Declaration.Type.ToString(); kind = "field"; break;
                case MethodDeclarationSyntax method: name = method.Identifier.ValueText; valueType = method.ReturnType.ToString(); kind = "method"; break;
                default: continue;
            }
            var publicMember = member.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)) || member is PropertyDeclarationSyntax && attributes.Any(a => a.Contains("Parameter"));
            var parameter = attributes.Any(a => a.Contains("Parameter") && !a.Contains("Cascading"));
            var cascading = attributes.Any(a => a.Contains("Cascading"));
            var callback = valueType.StartsWith("EventCallback", StringComparison.Ordinal) || valueType.StartsWith("Action", StringComparison.Ordinal) || valueType.StartsWith("Func", StringComparison.Ordinal);
            // Razor code is parsed inside a synthetic class, so map its lines back to the original file.
            var position = member.GetLocation().GetLineSpan().StartLinePosition;
            var source = SourceLocations.At(file, lineOffset + position.Line + (position.Line == 0 ? 1 : 0));
            if (lineOffset > 0 && position.Line == 0) source.Line = lineOffset;
            var signature = member.WithAttributeLists(default).NormalizeWhitespace().ToFullString();
            if (member is MethodDeclarationSyntax methodMember && methodMember.Body is not null)
                signature = signature[..signature.IndexOf('{')].Trim();
            if (member is PropertyDeclarationSyntax prop && prop.AccessorList is not null)
                signature = signature[..signature.IndexOf('{')].Trim() + " " + prop.AccessorList.ToString();
            if (member is PropertyDeclarationSyntax p && p.Initializer is not null) signature = signature.Split('=')[0].Trim();
            var existing = target.FirstOrDefault(m => m.Name == name);
            if (existing is null) target.Add(new MemberInfo { Name = name, Type = valueType, Signature = signature, Kind = kind, Summary = XmlSummary(member), Public = publicMember, Parameter = parameter, Cascading = cascading, Callback = callback, Source = source });
            else { existing.Summary = XmlSummary(member).Length > 0 ? XmlSummary(member) : existing.Summary; existing.Parameter |= parameter; existing.Cascading |= cascading; existing.Callback |= callback; }
        }
    }

    private static string XmlSummary(SyntaxNode node)
    {
        var trivia = node.GetLeadingTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));
        var text = string.Join("\n", trivia.Select(t => t.ToFullString()).SelectMany(x => x.Split('\n')).Select(x => Regex.Replace(x, @"^\s*///?\s?", "").Trim()));
        if (text.Length == 0) return "";
        try { return XElement.Parse("<root>" + text + "</root>").Element("summary")?.Value.Trim() ?? ""; }
        catch (System.Xml.XmlException) { return Regex.Replace(text, "<[^>]+>", " ").Trim(); }
    }
}
