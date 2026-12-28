using AutodocNet.Core;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Exercises solution-bounded project discovery and source-file ownership.</summary>
public sealed class ProjectDiscoveryTests
{
    [Fact]
    public void TraversesReferencesButDoesNotBuildOrReadExternalSolutionProjects()
    {
        using var temp = new TempProject();
        temp.Write("Main/Main.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"../Shared/Shared.csproj\"/><ProjectReference Include=\"../External/External.csproj\"/></ItemGroup></Project>");
        temp.Write("Shared/Shared.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"/>");
        temp.Write("External/External.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"/>");
        temp.Write("app.slnx", "<Solution><Project Path=\"Main/Main.csproj\"/><Project Path=\"Shared/Shared.csproj\"/></Solution>");
        var model = new DocumentationModel();
        ProjectDiscovery.Discover(new AnalysisOptions { Project = temp.Path("Main/Main.csproj"), Solution = temp.Path("app.slnx") }, model);
        Assert.Equal(new[] { "Main", "Shared" }, model.Projects.Select(p => p.Name));
        Assert.Contains(model.Diagnostics, d => d.Code == "EXTERNAL_PROJECT");
        Assert.Contains(model.Projects[0].ExternalReferences, p => p.Replace('\\', '/') == "../External/External.csproj");
    }

    [Fact]
    public void RejectsAmbiguousSolutionsAndSupportsSln()
    {
        using var temp = new TempProject();
        temp.Write("one.slnx", "<Solution/>");
        temp.Write("two.slnx", "<Solution/>");
        var exception = Assert.Throws<AutodocException>(() => ProjectDiscovery.Discover(new AnalysisOptions { WorkingDirectory = temp.Root }, new DocumentationModel()));
        Assert.Equal(2, exception.ExitCode);
        temp.Write("old.sln", "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"Main\", \"Main\\Main.csproj\", \"{A}\"\nEndProject");
        Assert.EndsWith("Main.csproj", ProjectDiscovery.ReadSolution(temp.Path("old.sln"))[0]);
    }

    [Fact]
    public void DoesNotDuplicateNestedProjectSources()
    {
        using var temp = new TempProject();
        temp.Write("Main/Main.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"Client/Client.csproj\"/></ItemGroup></Project>");
        temp.Write("Main/Page.razor", "@page \"/\"");
        temp.Write("Main/Client/Client.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"/>");
        temp.Write("Main/Client/Child.razor", "@page \"/child\"");
        var model = new DocumentationModel();
        ProjectDiscovery.Discover(new AnalysisOptions { Project = temp.Path("Main/Main.csproj") }, model);
        Assert.DoesNotContain(model.Projects[0].Sources, p => p.EndsWith("Child.razor"));
        Assert.Contains(model.Projects[1].Sources, p => p.EndsWith("Child.razor"));
    }
}

/// <summary>Creates an isolated temporary source tree and removes it after a test.</summary>
internal sealed class TempProject : IDisposable
{
    public string Root { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "autodoc-test-" + Guid.NewGuid().ToString("N"));
    public string Path(string path) => System.IO.Path.Combine(Root, path.Replace('/', System.IO.Path.DirectorySeparatorChar));
    public void Write(string path, string text) { var target = Path(path); Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!); File.WriteAllText(target, text); }
    public void Dispose() { if (Directory.Exists(Root)) Directory.Delete(Root, true); }
}
