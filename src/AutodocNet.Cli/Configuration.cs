using System.Text.Json;
using AutodocNet.Core;

namespace AutodocNet.Cli;

/// <summary>Loads the optional JSON configuration used by the command-line application.</summary>
public static class Configuration
{
    /// <summary>Loads an explicit configuration file or the default file in the working directory.</summary>
    /// <param name="path">Explicit configuration path, or <see langword="null"/> to use the default.</param>
    /// <param name="current">Directory used to resolve relative paths.</param>
    /// <returns>The parsed configuration, or an empty configuration when the default file is absent.</returns>
    /// <exception cref="AutodocException">An explicitly selected file is missing or its JSON is invalid.</exception>
    public static DocumentationConfig Load(string? path, string current)
    {
        var config = path is null ? Path.Combine(current, "autodoc.json") : Path.GetFullPath(path, current);
        if (!File.Exists(config))
        {
            if (path is not null) throw new AutodocException($"Configuration not found: {config}", 2);
            return new DocumentationConfig();
        }
        try
        {
            return JsonSerializer.Deserialize<DocumentationConfig>(File.ReadAllText(config), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new DocumentationConfig();
        }
        catch (JsonException ex) { throw new AutodocException($"Invalid configuration '{config}': {ex.Message}", 2); }
    }
}
