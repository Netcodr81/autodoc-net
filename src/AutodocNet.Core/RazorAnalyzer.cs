using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Razor.Language;
using Microsoft.AspNetCore.Razor.Language.Syntax;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AutodocNet.Core;

/// <summary>Extracts component metadata from Razor source using syntax and source-text heuristics.</summary>
public static class RazorAnalyzer
{
    // Razor's syntax root is nonpublic in the referenced API; fall back to text scanning if unavailable.
    private static readonly PropertyInfo? Root = typeof(RazorSyntaxTree).GetProperty("Root", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>Analyzes one Razor file as a component without compiling the project.</summary>
    /// <param name="path">Source file path.</param>
    /// <param name="text">Razor source text.</param>
    /// <param name="project">Containing project.</param>
    /// <returns>A component populated with source-derived metadata.</returns>
    public static ComponentInfo Analyze(string path, string text, ProjectInfo project)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var relative = ProjectDiscovery.Relative(Path.GetDirectoryName(project.Path)!, path);
        var component = new ComponentInfo
        {
            Id = $"component:{project.Name}:{name}", Name = name, Project = project.Id,
            Namespace = NamespaceFromPath(project, relative), Source = SourceLocations.At(path)
        };
        var options = RazorParserOptions.Create(b =>
        {
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("rendermode"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("attribute"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("layout"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("inherits"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("page"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("using"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("namespace"));
            b.Directives.Add(DirectiveDescriptor.CreateSingleLineDirective("inject"));
            b.Directives.Add(DirectiveDescriptor.CreateCodeBlockDirective("code"));
        }, "component");
        var tree = RazorSyntaxTree.Parse(RazorSourceDocument.Create(text, path), options);
        var root = Root?.GetValue(tree) as SyntaxNode;
        if (root is not null)
            foreach (var node in root.DescendantNodes())
            {
                if (node.GetType().Name is "MarkupStartTagSyntax" or "MarkupTagHelperStartTagSyntax")
                {
                    var tag = Regex.Match(node.ToFullString(), @"^<([A-Z][\w.]*)");
                    var position = (int?)node.GetType().GetProperty("Position", BindingFlags.Public | BindingFlags.Instance)?.GetValue(node) ?? 0;
                    if (tag.Success && IsComponent(tag.Groups[1].Value) && !InsideCode(text, position)) AddUnique(component.Usages, tag.Groups[1].Value);
                }
            }
        else
            foreach (Match match in Regex.Matches(text, @"<([A-Z][\w.]*)(?=[\s/>])"))
                if (IsComponent(match.Groups[1].Value) && !InsideCode(text, match.Index)) AddUnique(component.Usages, match.Groups[1].Value);
        foreach (Match match in Regex.Matches(text, @"<(?<component>[A-Z][\w.]*)\b(?<attrs>[^>]*?)@rendermode\s*=\s*""(?<mode>[^""]+)""", RegexOptions.Singleline))
        {
            var target = match.Groups["component"].Value;
            AddUnique(component.Usages, target);
            component.UsageModes[target] = NormalizeMode(match.Groups["mode"].Value);
            component.UsageModeDetails[target] = match.Groups["mode"].Value;
        }
        foreach (Match match in Regex.Matches(text, @"(?m)^\s*@(?<directive>page|layout|inherits|namespace|rendermode|inject|using)\s+(?<value>[^\r\n]+)"))
        {
            var value = match.Groups["value"].Value.Trim();
            if (match.Groups["directive"].Value == "rendermode" && value.StartsWith('='))
                continue;
            switch (match.Groups["directive"].Value)
            {
                case "page":
                    var route = Regex.Match(value, "^\"([^\"]+)\"").Groups[1].Value;
                    if (route.Length > 0) AddUnique(component.Routes, route);
                    break;
                case "layout": component.Layout = value; break;
                case "inherits": component.BaseClass = value; break;
                case "namespace": component.Namespace = value; break;
                case "rendermode": component.ExplicitRenderMode = NormalizeMode(value); break;
                case "inject":
                    var parts = Regex.Match(value, @"^([\w.<>, ?\[\]]+)\s+(\w+)");
                    if (parts.Success) AddUnique(component.Injects, parts.Groups[1].Value);
                    break;
            }
        }
        foreach (Match match in Regex.Matches(text, @"(?m)^\s*@attribute\s+\[.*?RenderMode(?:Attribute)?\s*\(\s*(?:typeof\s*\(\s*)?(?<mode>[\w.]+)", RegexOptions.IgnoreCase))
            if (component.ExplicitRenderMode.Length == 0) component.ExplicitRenderMode = NormalizeMode(match.Groups["mode"].Value);
        foreach (Match match in Regex.Matches(text, @"(?:href|NavigateTo)\s*(?:=|\()\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase))
        {
            var target = match.Groups[1].Value;
            if (target.StartsWith('/') || target.StartsWith('#') || !target.Contains(':')) AddUnique(component.Navigation, target);
        }
        // Wrap each Razor code block as a C# class so the C# member extractor can reuse Roslyn.
        foreach (var match in Regex.Matches(text, @"@code\s*\{").Cast<Match>())
        {
            var start = match.Index + match.Length;
            var end = CodeEnd(text, start);
            if (end >= 0)
            {
                var code = text[start..end];
                var unit = CSharpSyntaxTree.ParseText("class " + name + " { " + code + " }");
                var type = unit.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().FirstOrDefault();
                if (type is not null) CSharpAnalyzer.ReadMembers(component.Members, type, path, text[..start].Count(c => c == '\n') + 1, start - (text.LastIndexOf('\n', start - 1) + 1));
                if (type is not null) CSharpAnalyzer.ReadSummary(component, type);
                foreach (var injected in unit.GetRoot().DescendantNodes().OfType<PropertyDeclarationSyntax>().Where(p => p.AttributeLists.ToString().Contains("Inject")))
                    AddUnique(component.Injects, injected.Type.ToString());
            }
        }
        return component;
    }

    // Count braces only outside strings and comments so embedded braces do not end a Razor code block.
    private static int CodeEnd(string text, int start)
    {
        var depth = 1;
        var quote = '\0';
        var verbatim = false;
        var raw = false;
        var lineComment = false;
        var blockComment = false;
        for (var i = start; i < text.Length; i++)
        {
            var current = text[i];
            var next = i + 1 < text.Length ? text[i + 1] : '\0';
            if (lineComment) { if (current == '\n') lineComment = false; continue; }
            if (blockComment) { if (current == '*' && next == '/') { blockComment = false; i++; } continue; }
            if (quote != '\0')
            {
                if (raw)
                {
                    if (current == '"' && next == '"' && i + 2 < text.Length && text[i + 2] == '"') { quote = '\0'; raw = false; i += 2; }
                    continue;
                }
                if (verbatim && current == quote && next == quote) { i++; continue; }
                if (!verbatim && current == '\\') { i++; continue; }
                if (current == quote) quote = '\0';
                continue;
            }
            if (current == '/' && next == '/') { lineComment = true; i++; continue; }
            if (current == '/' && next == '*') { blockComment = true; i++; continue; }
            if (current is '"' or '\'')
            {
                quote = current;
                verbatim = current == '"' && i > 0 && text[i - 1] == '@';
                if (current == '"' && next == '"' && i + 2 < text.Length && text[i + 2] == '"') { raw = true; i += 2; continue; }
                continue;
            }
            if (current == '{') depth++;
            else if (current == '}' && --depth == 0) return i;
        }
        return -1;
    }

    private static bool InsideCode(string text, int index)
    {
        foreach (var match in Regex.Matches(text, @"@code\s*\{").Cast<Match>())
        {
            if (match.Index > index) return false;
            var end = CodeEnd(text, match.Index + match.Length);
            if (end < 0 || index < end) return true;
        }
        return false;
    }

    /// <summary>Normalizes common Blazor render-mode expressions to display names.</summary>
    /// <param name="value">Directive, attribute, or instance render-mode expression.</param>
    /// <returns>A recognized display name or the cleaned, unrecognized value.</returns>
    public static string NormalizeMode(string value)
    {
        var raw = value.Trim();
        var modeType = Regex.Match(raw, @"(?:new\s+|typeof\s*\(\s*)?(?<name>Interactive(?:Server|WebAssembly|Auto)RenderMode|StaticServerRenderMode)");
        var cleaned = modeType.Success ? modeType.Groups["name"].Value : raw.Split('(', 2)[0];
        cleaned = cleaned.Replace("RenderMode.", "").Replace("Microsoft.AspNetCore.Components.Web.RenderMode.", "").Replace("Attribute", "").Trim();
        if (cleaned.EndsWith("RenderMode", StringComparison.Ordinal)) cleaned = cleaned[..^10];
        if (cleaned.Equals("InteractiveServer", StringComparison.OrdinalIgnoreCase)) return "Interactive Server";
        if (cleaned.Equals("InteractiveWebAssembly", StringComparison.OrdinalIgnoreCase)) return "Interactive WebAssembly";
        if (cleaned.Equals("InteractiveAuto", StringComparison.OrdinalIgnoreCase)) return "Interactive Auto";
        if (cleaned.Equals("Static", StringComparison.OrdinalIgnoreCase) || cleaned.Equals("StaticServer", StringComparison.OrdinalIgnoreCase)) return "Static SSR";
        return cleaned.Length == 0 ? "" : cleaned;
    }

    /// <summary>Infers a namespace from the project name and relative component path.</summary>
    /// <param name="project">Containing project.</param>
    /// <param name="relative">Forward-slash-separated path relative to the project.</param>
    /// <returns>The inferred namespace.</returns>
    public static string NamespaceFromPath(ProjectInfo project, string relative)
    {
        var parts = relative.Split('/', StringSplitOptions.RemoveEmptyEntries).SkipLast(1).Where(p => p is not "Pages" and not "Components" and not "wwwroot");
        return string.Join('.', new[] { project.Name }.Concat(parts).Select(p => Regex.Replace(p, "[^A-Za-z0-9_]", "_")));
    }

    /// <summary>Adds a nonblank value unless a case-insensitive match already exists.</summary>
    /// <param name="values">Collection to update.</param>
    /// <param name="value">Value to add.</param>
    public static void AddUnique(List<string> values, string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !values.Contains(value, StringComparer.OrdinalIgnoreCase)) values.Add(value);
    }

    private static bool IsComponent(string name) => name.Length > 0 && char.IsUpper(name[0]) && name is not ("Router" or "RouteView" or "Found" or "NotFound" or "LayoutView" or "FocusOnNavigate" or "HeadOutlet" or "PageTitle" or "NavLink");
}
