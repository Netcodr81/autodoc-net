using AutodocNet.Core;
using AutodocNet.Renderer;

namespace AutodocNet.Cli;

public static class Program
{
    public static int Main(string[] args) => Run(args, Directory.GetCurrentDirectory(), Console.Out, Console.Error);

    public static int Run(string[] args, string current, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Contains("--help") || args.Contains("-h")) { output.WriteLine(Options.Help); return 0; }
            if (args.Contains("--version") || args.Contains("-V")) { output.WriteLine(typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.1.2"); return 0; }
            var options = Options.Parse(args);
            options.WorkingDirectory = current;
            var config = Configuration.Load(options.Config, current);
            var configRoot = options.Config is null ? current : Path.GetDirectoryName(Path.GetFullPath(options.Config, current))!;
            if (options.Config is not null)
                foreach (var guide in config.Guides)
                    if (!Path.IsPathRooted(guide.Path)) guide.Path = Path.GetFullPath(guide.Path, configRoot);
            options.Project = Resolve(options.Project, current);
            options.Solution = Resolve(options.Solution, current);
            var model = DocumentationAnalyzer.Analyze(options, config);
            var destination = options.Output is not null ? Path.GetFullPath(options.Output, current) : Path.GetFullPath(config.Output ?? "autodoc", configRoot);
            if (model.Projects.Any(p => p.Sources.Any(s => IsWithin(destination, s))))
                throw new AutodocException("The output directory contains analyzed sources; choose a different output.", 2);
            SiteGenerator.Generate(model, destination, options.Clean);
            foreach (var diagnostic in model.Diagnostics)
                if (options.Verbose || diagnostic.Severity != "info") error.WriteLine($"{diagnostic.Severity} {diagnostic.Code}: {diagnostic.Message}");
            output.WriteLine($"Generated {model.Components.Count} components, {model.Services.Count} services, {model.Routes.Count} routes and {model.Guides.Count} guides in {destination}");
            return 0;
        }
        catch (AutodocException ex) { error.WriteLine(ex.Message); return ex.ExitCode; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { error.WriteLine($"Generation failed: {ex.Message}"); return 1; }
    }

    private static string? Resolve(string? path, string current) => path is null ? null : Path.GetFullPath(path, current);
    private static bool IsWithin(string root, string path) => Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
