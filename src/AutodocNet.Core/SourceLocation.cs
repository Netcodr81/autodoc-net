namespace AutodocNet.Core;

/// <summary>Creates source locations for model entities and diagnostics.</summary>
public static class SourceLocations
{
    /// <summary>Creates a location for a file and one-based line number.</summary>
    /// <param name="file">Source file path.</param>
    /// <param name="line">Line number, or zero when unspecified.</param>
    /// <returns>A new source location.</returns>
    public static SourceLocation At(string file, int line = 1) => new() { File = file, Line = line };
}
