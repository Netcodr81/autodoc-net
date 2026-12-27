using System.Text.Json;
using AutodocNet.Core;

namespace AutodocNet.Cli;

public static class Configuration
{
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
