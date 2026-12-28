using AutodocNet.Core;
using AutodocNet.Renderer;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Checks offline site generation, output ownership, cleanup, and guide ordering.</summary>
public sealed class SiteTests
{
    [Fact]
    public void SiteIsOfflineDeterministicAndSafe()
    {
        using var temp = new TempProject();
        var model = new DocumentationModel { Title = "Sample", Root = temp.Root };
        model.Guides.Add(new Guide { Id = "guide:README.md", Title = "README", Path = "README.md", Body = "# Hello\n\n<script>alert(1)</script>" });
        var output = temp.Path("output");
        SiteGenerator.Generate(model, output);
        var files = Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).ToDictionary(p => Path.GetRelativePath(output, p), File.ReadAllBytes);
        SiteGenerator.Generate(model, output);
        foreach (var pair in files) Assert.Equal(pair.Value, File.ReadAllBytes(Path.Combine(output, pair.Key)));
        Assert.True(File.Exists(Path.Combine(output, "assets", "site.css")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "graph.js")));
        Assert.True(File.Exists(Path.Combine(output, "assets", "search.js")));
        Assert.DoesNotContain("<script>alert(1)</script>", string.Join("\n", files.Where(p => p.Key.EndsWith(".html")).Select(p => System.Text.Encoding.UTF8.GetString(p.Value))));
    }

    [Fact]
    public void DefaultPreservesUnownedFilesAndRefusesConflictingNames()
    {
        using var temp = new TempProject();
        temp.Write("output/user.txt", "keep");
        var model = new DocumentationModel { Root = temp.Root };
        SiteGenerator.Generate(model, temp.Path("output"));
        Assert.Equal("keep", File.ReadAllText(temp.Path("output/user.txt")));
        temp.Write("collision/index.html", "keep collision");
        var exception = Assert.Throws<AutodocException>(() => SiteGenerator.Generate(model, temp.Path("collision")));
        Assert.Equal(1, exception.ExitCode);
        Assert.Equal("keep collision", File.ReadAllText(temp.Path("collision/index.html")));
    }

    [Fact]
    public void CleanEmptiesEverythingIncludingUnownedFilesAndNestedDirectories()
    {
        using var temp = new TempProject();
        temp.Write("output/index.html/old.txt", "directory at a generated filename");
        temp.Write("output/custom/nested/file.txt", "unrelated");
        temp.Write("output/.autodoc-manifest.json", "invalid old manifest");
        var model = new DocumentationModel { Root = temp.Root };
        SiteGenerator.Generate(model, temp.Path("output"), clean: true);
        Assert.False(Directory.Exists(temp.Path("output/custom")));
        Assert.False(Directory.Exists(temp.Path("output/index.html")));
        Assert.True(File.Exists(temp.Path("output/index.html")));
        Assert.True(File.Exists(temp.Path("output/.autodoc-manifest.json")));
        Assert.NotEqual("invalid old manifest", File.ReadAllText(temp.Path("output/.autodoc-manifest.json")));
    }

    [Fact]
    public void DefaultKeepsStaleGeneratedFilesWhileCleanRemovesThem()
    {
        using var temp = new TempProject();
        var model = new DocumentationModel { Root = temp.Root };
        model.Guides.Add(new Guide { Id = "guide:old.md", Title = "Old", Path = "old.md", Body = "Old" });
        SiteGenerator.Generate(model, temp.Path("output"));
        model.Guides.Clear();
        SiteGenerator.Generate(model, temp.Path("output"));
        Assert.True(File.Exists(temp.Path("output/guides/Old.html")));
        SiteGenerator.Generate(model, temp.Path("output"), clean: true);
        Assert.False(File.Exists(temp.Path("output/guides/Old.html")));
    }

    [Fact]
    public void CleanStillRefusesTheSourceRootAndItsAncestors()
    {
        using var temp = new TempProject();
        temp.Write("source/keep.txt", "keep");
        var model = new DocumentationModel { Root = temp.Path("source") };
        Assert.Throws<AutodocException>(() => SiteGenerator.Generate(model, temp.Path("source"), clean: true));
        Assert.Throws<AutodocException>(() => SiteGenerator.Generate(model, temp.Root, clean: true));
        Assert.Equal("keep", File.ReadAllText(temp.Path("source/keep.txt")));
    }

    [Fact]
    public void ConfiguredAbsoluteGuidePathsAreNotDuplicatedAndKeepTheirOrder()
    {
        using var temp = new TempProject();
        temp.Write("README.md", "# Home");
        temp.Write("docs/architecture.md", "# Architecture");
        var model = new DocumentationModel();
        var config = new DocumentationConfig();
        config.Guides.Add(new GuideOptions { Title = "Start here", Path = temp.Path("README.md") });
        config.Guides.Add(new GuideOptions { Title = "Architecture", Path = temp.Path("docs/architecture.md") });
        GuideDiscovery.Discover(model, temp.Root, new AnalysisOptions(), config);
        Assert.Equal(new[] { "Start here", "Architecture" }, model.Guides.Select(g => g.Title));
        SiteGenerator.Generate(model, temp.Path("output"));
        var html = File.ReadAllText(temp.Path("output/guides/index.html"));
        html = html[html.IndexOf("<main", StringComparison.Ordinal)..];
        Assert.True(html.IndexOf("Start here", StringComparison.Ordinal) < html.IndexOf("Architecture", StringComparison.Ordinal));
    }
}
