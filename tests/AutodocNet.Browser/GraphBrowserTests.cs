using AutodocNet.Core;
using AutodocNet.Renderer;
using Xunit;

namespace AutodocNet.Browser;

/// <summary>Checks the generated graph page contract and its local assets.</summary>
public sealed class GraphBrowserTests
{
    [Fact]
    public void GraphContractHasTypedEdgesLegendAndLocalAssets()
    {
        var root = Path.Combine(Path.GetTempPath(), "autodoc-graph-" + Guid.NewGuid().ToString("N"));
        try
        {
            var model = new DocumentationModel();
            model.Projects.Add(new ProjectInfo { Id = "project:App", Name = "App" });
            model.Components.Add(new ComponentInfo { Id = "component:App:Page", Name = "Page", Project = "project:App" });
            GraphBuilder.Edge(model, "project:App", "component:App:Page", "contains", "source");
            SiteGenerator.Generate(model, root);
            var html = File.ReadAllText(Path.Combine(root, "graphs", "dependency.html"));
            Assert.Contains("legend", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("component:App:Page", html);
            Assert.Contains("graph.js", html);
            Assert.True(File.Exists(Path.Combine(root, "assets", "graph.js")));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
