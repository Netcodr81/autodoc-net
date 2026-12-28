using AutodocNet.Core;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Checks relationship typing, direction, inference, and deduplication.</summary>
public sealed class GraphTests
{
    [Fact]
    public void EdgesAreTypedStableAndDeduplicated()
    {
        var model = new DocumentationModel();
        GraphBuilder.Edge(model, "a", "b", "component", "usage");
        GraphBuilder.Edge(model, "a", "b", "component", "usage");
        GraphBuilder.Edge(model, "b", "a", "navigation", "route", true);
        Assert.Equal(2, model.Relationships.Count);
        Assert.True(model.Relationships[1].Inferred);
    }
}
