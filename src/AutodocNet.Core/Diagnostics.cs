namespace AutodocNet.Core;

public sealed class AutodocException(string message, int exitCode = 1) : Exception(message)
{
    public int ExitCode { get; } = exitCode;
}

public static class Diagnostics
{
    public static void Add(DocumentationModel model, string code, string message, string file = "", int line = 0, string severity = "warning")
    {
        if (!model.Diagnostics.Any(d => d.Code == code && d.Message == message && d.Source.File == file && d.Source.Line == line))
            model.Diagnostics.Add(new Diagnostic { Code = code, Message = message, Source = SourceLocations.At(file, line), Severity = severity });
    }
}
