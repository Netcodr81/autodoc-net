using AutodocNet.Core;

namespace AutodocNet.Cli;

/// <summary>Parses the command-line options supported by autodoc-net.</summary>
public static class Options
{
    /// <summary>Parses option names and values into analysis options.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>The parsed options; repeatable guide globs retain their input order.</returns>
    /// <exception cref="AutodocException">An option is unknown or missing a value.</exception>
    public static AnalysisOptions Parse(string[] args)
    {
        var result = new AnalysisOptions();
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (argument == "--verbose") { result.Verbose = true; continue; }
            if (argument is "--clean" or "--empty" or "--empty-output") { result.Clean = true; continue; }
            if (argument is "--help" or "-h" or "--version" or "-V") continue;
            if (!argument.StartsWith("--", StringComparison.Ordinal)) throw new AutodocException($"Unknown argument '{argument}'. Use --help.", 2);
            if (argument is not ("--project" or "--solution" or "--config" or "--output" or "--name" or "--docs" or "--exclude"))
                throw new AutodocException($"Unknown option '{argument}'. Use --help.", 2);
            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                throw new AutodocException($"Option '{argument}' requires a value.", 2);
            var value = args[++index];
            switch (argument)
            {
                case "--project": result.Project = value; break;
                case "--solution": result.Solution = value; break;
                case "--config": result.Config = value; break;
                case "--output": result.Output = value; break;
                case "--name": result.Name = value; break;
                case "--docs": result.Docs.Add(value); break;
                case "--exclude": result.Exclude.Add(value); break;
                default: throw new AutodocException($"Unknown option '{argument}'. Use --help.", 2);
            }
        }
        return result;
    }

    /// <summary>Help text printed by the command-line application.</summary>
    public const string Help = """
autodoc-net - offline static documentation for Blazor

Usage: autodoc-net [options]
  --project <file>    Select a .csproj
  --solution <file>   Select a .sln or .slnx
  --output <folder>   Output folder (default: ./autodoc)
  --config <file>     Configuration file (default: autodoc.json)
  --name <title>      Documentation title
  --docs <glob>       Markdown guide glob (repeatable)
  --exclude <glob>    Exclude a guide glob (repeatable)
  --verbose           Print additional diagnostics
  --clean             Empty the output directory before writing (default: false)
  --empty, --empty-output
                      Aliases for --clean; deletes unrelated files too
  --help, -h          Show this help
  --version, -V       Show the tool version
""";
}
