namespace AutodocNet.Core;

public static class SourceLocations
{
    public static SourceLocation At(string file, int line = 1) => new() { File = file, Line = line };
}
