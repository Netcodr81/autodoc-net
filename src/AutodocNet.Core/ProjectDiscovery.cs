using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AutodocNet.Core;

/// <summary>Discovers a selected project, its source files, and eligible project references without invoking MSBuild.</summary>
public static class ProjectDiscovery
{
    /// <summary>Compares paths case-insensitively on Windows and case-sensitively on other platforms.</summary>
    public static readonly StringComparer Paths = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>Selects a project and populates the model with its reachable project references.</summary>
    /// <param name="options">Project, solution, and working-directory selection.</param>
    /// <param name="model">Model receiving projects, the source root, and diagnostics.</param>
    /// <returns>The selected project and the solution or project root directory.</returns>
    /// <exception cref="AutodocException">A selection is ambiguous, missing, or invalid.</exception>
    public static (ProjectInfo Selected, string Root) Discover(AnalysisOptions options, DocumentationModel model)
    {
        var current = options.WorkingDirectory ?? Directory.GetCurrentDirectory();
        var solution = options.Solution is null ? null : Path.GetFullPath(options.Solution, current);
        var selected = options.Project is null ? null : Path.GetFullPath(options.Project, current);
        if (solution is not null && !File.Exists(solution)) throw new AutodocException($"Solution not found: {solution}", 3);
        if (selected is not null && !File.Exists(selected)) throw new AutodocException($"Project not found: {selected}", 3);
        if (solution is null && selected is null)
        {
            var found = FindSolutions(current);
            if (found.Count == 1)
            {
                var localProjects = FindProjects(current);
                if (localProjects.Count == 1 && !ReadSolution(found[0]).Contains(localProjects[0], Paths)) selected = localProjects[0];
                else solution = found[0];
            }
            else if (found.Count > 1) throw new AutodocException("Multiple solutions found; choose one with --solution.", 2);
        }
        if (selected is null)
        {
            var projects = solution is null ? FindProjects(current) : ReadSolution(solution);
            var local = projects.Where(p => Paths.Equals(Path.GetDirectoryName(p), current)).ToList();
            if (local.Count == 1) selected = local[0];
            else if (projects.Count == 1) selected = projects[0];
            else if (projects.Count == 0) throw new AutodocException("No project was found. Specify --project.", 3);
            else throw new AutodocException($"Multiple projects found ({string.Join(", ", projects.Select(Path.GetFileName))}); select one with --project.", 2);
        }
        // A selected solution bounds traversal; references outside it remain external.
        var solutionProjects = solution is null ? null : ReadSolution(solution).ToHashSet(Paths);
        if (solutionProjects is not null && !solutionProjects.Contains(selected))
            throw new AutodocException("Selected project is not part of the specified solution.", 2);
        if (solution is null && options.Solution is null)
        {
            var discovered = FindSolutions(Path.GetDirectoryName(selected)!);
            if (discovered.Count == 1)
            {
                var listed = ReadSolution(discovered[0]).ToHashSet(Paths);
                if (listed.Contains(selected)) { solution = discovered[0]; solutionProjects = listed; }
            }
        }
        var root = solution is null ? Path.GetDirectoryName(selected)! : Path.GetDirectoryName(solution)!;
        var visited = new HashSet<string>(Paths);
        var queue = new Queue<string>();
        queue.Enqueue(selected);
        while (queue.TryDequeue(out var file))
        {
            if (!visited.Add(file)) continue;
            var project = ReadProject(file, model);
            model.Projects.Add(project);
            foreach (var reference in project.References.ToArray())
            {
                var referenced = Path.GetFullPath(reference, Path.GetDirectoryName(file)!);
                if (!File.Exists(referenced))
                {
                    project.ExternalReferences.Add(reference);
                    project.References.Remove(reference);
                    Diagnostics.Add(model, "PROJECT_REF", $"Referenced project not found: {reference}", file);
                }
                else if (solutionProjects is not null && !solutionProjects.Contains(referenced))
                {
                    project.ExternalReferences.Add(reference);
                    project.References.Remove(reference);
                    Diagnostics.Add(model, "EXTERNAL_PROJECT", $"Referenced project is outside the selected solution: {reference}", file);
                }
                else
                {
                    project.References[project.References.IndexOf(reference)] = referenced;
                    queue.Enqueue(referenced);
                }
            }
        }
        var result = model.Projects.First(p => Paths.Equals(p.Path, selected));
        model.Root = root;
        return (result, root);
    }

    private static ProjectInfo ReadProject(string path, DocumentationModel model)
    {
        XDocument xml;
        try { xml = XDocument.Load(path); }
        catch (Exception ex) when (ex is System.Xml.XmlException or IOException) { throw new AutodocException($"Cannot read project '{path}': {ex.Message}", 3); }
        var project = new ProjectInfo { Path = path, Name = Path.GetFileNameWithoutExtension(path), Id = "project:" + Path.GetFileNameWithoutExtension(path) };
        var sdk = (string?)xml.Root?.Attribute("Sdk") ?? "";
        if (!sdk.StartsWith("Microsoft.NET.Sdk", StringComparison.OrdinalIgnoreCase))
            Diagnostics.Add(model, "PROJECT_SDK", "Non-SDK project: only explicit source includes and project references can be analyzed.", path);
        foreach (var reference in xml.Descendants().Where(x => x.Name.LocalName == "ProjectReference"))
        {
            var value = (string?)reference.Attribute("Include") ?? (string?)reference.Attribute("Update");
            if (value is not null && !value.Contains("$(", StringComparison.Ordinal))
                project.References.Add(value.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar));
            else if (value is not null) Diagnostics.Add(model, "DYNAMIC_REFERENCE", $"Dynamic project reference cannot be resolved: {value}", path);
        }
        var dir = Path.GetDirectoryName(path)!;
        var explicitIncludes = xml.Descendants().Where(x => x.Name.LocalName is "Compile" or "Content" or "RazorComponent")
            .Select(x => (string?)x.Attribute("Include")).Where(x => x is not null && !x.Contains("$(", StringComparison.Ordinal)).Cast<string>().ToList();
        if (explicitIncludes.Count > 0)
            foreach (var include in explicitIncludes)
                foreach (var match in Expand(dir, include))
                    if (IsSource(match)) project.Sources.Add(match);
        // Approximate SDK default items without evaluating MSBuild; nested projects are excluded.
        if (sdk.StartsWith("Microsoft.NET.Sdk", StringComparison.OrdinalIgnoreCase))
            foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Where(IsSource))
                if (!IsIgnored(file, dir) && !project.Sources.Contains(file, Paths)) project.Sources.Add(file);
        foreach (var exclude in xml.Descendants().Where(x => x.Name.LocalName is "Compile" or "Content" or "RazorComponent").Where(x => x.Attribute("Remove") is not null)
                     .Select(x => (string?)x.Attribute("Remove")).OfType<string>())
            project.Sources.RemoveAll(x => Glob.Match(exclude, Relative(dir, x)));
        project.Sources.Sort(StringComparer.OrdinalIgnoreCase);
        project.References.Sort(StringComparer.OrdinalIgnoreCase);
        return project;
    }

    /// <summary>Reads distinct C# project paths from a solution or XML solution file.</summary>
    /// <param name="path">Path to a .sln or .slnx file.</param>
    /// <returns>Normalized project paths sorted case-insensitively.</returns>
    /// <exception cref="AutodocException">The solution extension or XML content is invalid.</exception>
    public static List<string> ReadSolution(string path)
    {
        if (Path.GetExtension(path).Equals(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            try { return XDocument.Load(path).Descendants().Where(x => x.Name.LocalName == "Project")
                .Select(x => (string?)x.Attribute("Path")).OfType<string>().Where(x => x.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                .Select(x => Normalize(path, x)).Distinct(Paths).Order(StringComparer.OrdinalIgnoreCase).ToList(); }
            catch (System.Xml.XmlException ex) { throw new AutodocException($"Invalid solution '{path}': {ex.Message}", 3); }
        }
        if (!Path.GetExtension(path).Equals(".sln", StringComparison.OrdinalIgnoreCase))
            throw new AutodocException("Solution must be .sln or .slnx.", 3);
        var text = File.ReadAllText(path);
        return Regex.Matches(text, "^\\s*Project\\([^\\r\\n]+?\\)\\s*=\\s*\"[^\"]+\",\\s*\"([^\"]+\\.csproj)\"", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Select(m => Normalize(path, m.Groups[1].Value)).Distinct(Paths).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string Normalize(string solution, string value) => Path.GetFullPath(value.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar), Path.GetDirectoryName(solution)!);
    /// <summary>Returns a relative path with forward slashes for model and glob comparisons.</summary>
    /// <param name="root">Base directory.</param>
    /// <param name="path">Path to relativize.</param>
    /// <returns>The normalized relative path.</returns>
    public static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');
    private static List<string> FindProjects(string current) => Directory.EnumerateFiles(current, "*.csproj", SearchOption.TopDirectoryOnly).Order(StringComparer.OrdinalIgnoreCase).ToList();
    private static List<string> FindSolutions(string current)
    {
        var dir = new DirectoryInfo(current);
        while (dir is not null)
        {
            var found = dir.GetFiles().Where(f => f.Extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase))
                .Select(f => f.FullName).Order(StringComparer.OrdinalIgnoreCase).ToList();
            if (found.Count > 0) return found;
            dir = dir.Parent;
        }
        return [];
    }

    private static bool IsSource(string path) => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".razor", StringComparison.OrdinalIgnoreCase);
    private static bool IsIgnored(string path, string root)
    {
        if (Relative(root, path).Split('/').Any(p => p is "bin" or "obj" or ".git" or "autodoc" or "node_modules")) return true;
        var dir = Path.GetDirectoryName(path);
        while (dir is not null && !Paths.Equals(dir, root))
        {
            if (Directory.EnumerateFiles(dir, "*.csproj").Any()) return true;
            dir = Path.GetDirectoryName(dir);
        }
        return false;
    }
    private static IEnumerable<string> Expand(string root, string pattern)
    {
        var native = pattern.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        var exact = Path.GetFullPath(native, root);
        if (File.Exists(exact)) return [exact];
        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(p => !IsIgnored(p, root) && Glob.Match(pattern, Relative(root, p)));
    }
}

/// <summary>Matches the subset of glob syntax used for source and guide discovery.</summary>
public static class Glob
{
    /// <summary>Matches a path case-insensitively using <c>*</c>, <c>**/</c>, and <c>?</c> wildcards.</summary>
    /// <param name="pattern">Glob pattern with either directory separator.</param>
    /// <param name="path">Path to match.</param>
    /// <returns><see langword="true"/> when the whole path matches the pattern.</returns>
    public static bool Match(string pattern, string path)
    {
        var expression = "^" + Regex.Escape(pattern.Replace('\\', '/').TrimStart('/'))
            .Replace(@"\*\*/", "(?:.*/)?").Replace(@"\*", "[^/]*").Replace(@"\?", "[^/]") + "$";
        return Regex.IsMatch(path.Replace('\\', '/'), expression, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
