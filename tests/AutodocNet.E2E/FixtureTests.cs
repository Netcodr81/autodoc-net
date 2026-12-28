using System.Diagnostics;
using Xunit;

namespace AutodocNet.E2E;

/// <summary>Runs the installed tool against representative Blazor hosting models.</summary>
public sealed class FixtureTests
{
    [Fact]
    public void PackedToolPreservesOutputUnlessCleanIsPassed()
    {
        var root = RepoRoot();
        var output = Path.Combine(Path.GetTempPath(), "autodoc-clean-" + Guid.NewGuid().ToString("N"));
        try
        {
            var tool = PackedTool.Get();
            var project = Path.Combine(root, "tests", "fixtures", "BlazorServer", "BlazorServer.csproj");
            var args = $"--project \"{project}\" --output \"{output}\"";
            var initial = Run(tool, args);
            Assert.True(initial.Code == 0, initial.Output + initial.Error);
            var custom = Path.Combine(output, "custom", "keep.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(custom)!);
            File.WriteAllText(custom, "keep");
            var second = Run(tool, args);
            Assert.True(second.Code == 0, second.Output + second.Error);
            Assert.Equal("keep", File.ReadAllText(custom));
            var clean = Run(tool, args + " --clean");
            Assert.True(clean.Code == 0, clean.Output + clean.Error);
            Assert.False(Directory.Exists(Path.GetDirectoryName(custom)));
            Assert.True(File.Exists(Path.Combine(output, "index.html")));
        }
        finally { if (Directory.Exists(output)) Directory.Delete(output, true); }
    }

    [Theory]
    [InlineData("BlazorServer", "Interactive Server")]
    [InlineData("BlazorWasm", "Standalone WebAssembly")]
    [InlineData("BlazorWebAppStatic", "Static SSR")]
    [InlineData("BlazorWebAppServer", "Interactive Server")]
    [InlineData("BlazorWebAppWasm", "Interactive WebAssembly")]
    [InlineData("BlazorWebAppAuto", "Interactive Auto")]
    [InlineData("BlazorWebAppMixed", "Interactive Auto")]
    public void PackedToolDocumentsEveryRenderingModel(string fixture, string mode)
    {
        var root = RepoRoot();
        var output = Path.Combine(Path.GetTempPath(), "autodoc-e2e-" + Guid.NewGuid().ToString("N"));
        try
        {
            var tool = PackedTool.Get();
            var project = Path.Combine(root, "tests", "fixtures", fixture, fixture + ".csproj");
            var (code, stdout, stderr) = Run(tool, $"--project \"{project}\" --output \"{output}\"");
            Assert.True(code == 0, stdout + stderr);
            Assert.True(File.Exists(Path.Combine(output, "index.html")));
            Assert.Contains(mode, string.Join("\n", Directory.EnumerateFiles(output, "*.html", SearchOption.AllDirectories).Select(File.ReadAllText)));
            Assert.True(Directory.EnumerateFiles(output, "*.html", SearchOption.AllDirectories).Count() >= 3);
            Assert.DoesNotContain("https://cdn", string.Join("\n", Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Where(p => p.EndsWith(".html") || p.EndsWith(".js")).Select(File.ReadAllText)));
        }
        finally { if (Directory.Exists(output)) Directory.Delete(output, true); }
    }

    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "autodoc-net.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    internal static (int Code, string Output, string Error) Run(string file, string args)
    {
        var start = new ProcessStartInfo(file, args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1";
        using var process = Process.Start(start)!;
        // Drain both redirected streams concurrently to avoid blocking a verbose child process.
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(60000))
        {
            process.Kill(true);
            return (-1, "", "Process timed out: " + file + " " + args);
        }
        Task.WhenAny(Task.WhenAll(stdout, stderr), Task.Delay(3000)).GetAwaiter().GetResult();
        return (process.ExitCode, stdout.IsCompletedSuccessfully ? stdout.Result : "", stderr.IsCompletedSuccessfully ? stderr.Result : "");
    }
}

/// <summary>Packs and installs the tool once per test process from an isolated local feed.</summary>
internal static class PackedTool
{
    private static readonly Lazy<string> Tool = new(() =>
    {
        var root = FixtureTests.RepoRoot();
        var temp = Path.Combine(Path.GetTempPath(), "autodoc-package-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var feed = Path.Combine(temp, "feed");
        Directory.CreateDirectory(feed);
        var project = Path.Combine(root, "src", "AutodocNet.Cli", "AutodocNet.Cli.csproj");
        var configuration = AppContext.BaseDirectory.Split(Path.DirectorySeparatorChar).Any(x => x.Equals("Release", StringComparison.OrdinalIgnoreCase)) ? "Release" : "Debug";
        var (pack, output, error) = FixtureTests.Run("dotnet", $"pack \"{project}\" -c {configuration} --no-build -o \"{feed}\"");
        if (pack != 0) throw new InvalidOperationException(output + error);
        var config = Path.Combine(temp, "NuGet.Config");
        File.WriteAllText(config, $"<configuration><packageSources><clear/><add key=\"local\" value=\"{feed}\"/></packageSources></configuration>");
        var install = Path.Combine(temp, "tool");
        var version = typeof(AutodocNet.Cli.Program).Assembly.GetName().Version?.ToString(3) ?? throw new InvalidOperationException("Tool version not found.");
        var (code, stdout, stderr) = FixtureTests.Run("dotnet", $"tool install autodoc-net --tool-path \"{install}\" --version {version} --configfile \"{config}\"");
        if (code != 0) throw new InvalidOperationException(stdout + stderr);
        return Path.Combine(install, OperatingSystem.IsWindows() ? "autodoc-net.exe" : "autodoc-net");
    });
    public static string Get() => Tool.Value;
}
