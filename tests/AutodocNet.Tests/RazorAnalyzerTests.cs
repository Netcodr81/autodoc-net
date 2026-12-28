using AutodocNet.Core;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Exercises Razor directives, component members, and code-block parsing.</summary>
public sealed class RazorAnalyzerTests
{
    [Fact]
    public void ParsesRazorComponentsParametersRoutesAndModes()
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Razor\"/>");
        temp.Write("Page.razor", """
@page "/hello/{name}"
@rendermode InteractiveServer
@layout MainLayout
@inject IWeatherService Weather
<Child Value="@Name" />
@code {
    [Parameter] public string Name { get; set; } = "";
    [Parameter] public EventCallback<string> Changed { get; set; }
    [CascadingParameter] public string Theme { get; set; } = "";
}
""");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        var component = Assert.Single(model.Components);
        Assert.Equal("Interactive Server", component.ExplicitRenderMode);
        Assert.Equal("/hello/{name}", Assert.Single(component.Routes));
        Assert.Contains("Child", component.Usages);
        Assert.Contains("IWeatherService", component.Injects);
        Assert.Equal("MainLayout", component.Layout);
        Assert.True(component.Members.Single(m => m.Name == "Name").Parameter);
        Assert.True(component.Members.Single(m => m.Name == "Changed").Callback);
        Assert.True(component.Members.Single(m => m.Name == "Theme").Cascading);
    }

    [Fact]
    public void BracesInStringsAndCommentsDoNotEndTheCodeBlock()
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Razor\"/>");
        temp.Write("Page.razor", """
@code {
    private string value = "}";
    // {
    [Parameter] public string Name { get; set; } = "";
}
""");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        Assert.True(Assert.Single(model.Components).Members.Single(m => m.Name == "Name").Parameter);
    }

    [Fact]
    public void GenericTypesAndFrameworkComponentsAreNotUnresolvedUsages()
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Razor\"/>");
        temp.Write("Page.razor", "<PageTitle>Title</PageTitle>\n@code { private EventCallback<Product> callback; }");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        Assert.Empty(Assert.Single(model.Components).Usages);
        Assert.DoesNotContain(model.Diagnostics, d => d.Code == "UNKNOWN_COMPONENT");
    }
}
