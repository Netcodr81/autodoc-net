using AutodocNet.Cli;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Exercises CLI exit codes, help output, and opt-in cleanup flags.</summary>
public sealed class CliTests
{
    [Fact]
    public void HelpVersionAndInvalidArgumentsUseExpectedCodes()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, Program.Run(["--help"], Directory.GetCurrentDirectory(), output, error));
        Assert.Contains("--project", output.ToString());
        Assert.Equal(0, Program.Run(["--version"], Directory.GetCurrentDirectory(), output, error));
        Assert.Equal(2, Program.Run(["--unknown"], Directory.GetCurrentDirectory(), output, error));
        Assert.Contains("Unknown option", error.ToString());
    }

    [Theory]
    [InlineData("--clean")]
    [InlineData("--empty")]
    [InlineData("--empty-output")]
    public void EmptyFlagsAreOptIn(string flag)
    {
        Assert.False(Options.Parse([]).Clean);
        Assert.True(Options.Parse([flag]).Clean);
    }
}
