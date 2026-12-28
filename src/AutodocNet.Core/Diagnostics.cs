namespace AutodocNet.Core;

/// <summary>Represents an expected generation failure with a command-line exit code.</summary>
/// <param name="message">Message displayed to the user.</param>
/// <param name="exitCode">Exit code returned by the command-line application.</param>
public sealed class AutodocException(string message, int exitCode = 1) : Exception(message)
{
    /// <summary>Gets the exit code associated with the failure.</summary>
    public int ExitCode { get; } = exitCode;
}

/// <summary>Adds source diagnostics to a documentation model.</summary>
public static class Diagnostics
{
    /// <summary>Adds a diagnostic unless one with the same code, message, file, and line already exists.</summary>
    /// <param name="model">Model receiving the diagnostic.</param>
    /// <param name="code">Stable diagnostic code.</param>
    /// <param name="message">Human-readable description.</param>
    /// <param name="file">Associated source file, if known.</param>
    /// <param name="line">One-based source line, or zero when unspecified.</param>
    /// <param name="severity">Diagnostic severity.</param>
    public static void Add(DocumentationModel model, string code, string message, string file = "", int line = 0, string severity = "warning")
    {
        if (!model.Diagnostics.Any(d => d.Code == code && d.Message == message && d.Source.File == file && d.Source.Line == line))
            model.Diagnostics.Add(new Diagnostic { Code = code, Message = message, Source = SourceLocations.At(file, line), Severity = severity });
    }
}
