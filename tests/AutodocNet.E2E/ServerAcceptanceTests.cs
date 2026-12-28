using Xunit;

namespace AutodocNet.E2E;

/// <summary>Checks the documented surfaces produced for the legacy Blazor Server fixture.</summary>
public sealed class ServerAcceptanceTests
{
    [Fact]
    public void SimpleServerFixtureHasAllRequestedSurfaces()
    {
        var root = FixtureTests.RepoRoot();
        var output = Path.Combine(Path.GetTempPath(), "autodoc-acceptance-" + Guid.NewGuid().ToString("N"));
        try
        {
            var project = Path.Combine(root, "tests", "fixtures", "BlazorServer", "BlazorServer.csproj");
            var (code, stdout, stderr) = FixtureTests.Run(PackedTool.Get(), $"--project \"{project}\" --output \"{output}\"");
            Assert.True(code == 0, stdout + stderr);
            var html = string.Join("\n", Directory.EnumerateFiles(output, "*.html", SearchOption.AllDirectories).Select(File.ReadAllText));
            foreach (var term in new[] { "Counter", "WeatherService", "Shared", "EventCallback", "weather.refresh", "MainLayout", "README" })
                Assert.Contains(term, html);
        }
        finally { if (Directory.Exists(output)) Directory.Delete(output, true); }
    }
}
