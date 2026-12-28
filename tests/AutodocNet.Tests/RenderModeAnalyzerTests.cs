using AutodocNet.Core;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Checks hosting-model detection, render-mode propagation, and route resolution.</summary>
public sealed class RenderModeAnalyzerTests
{
    [Theory]
    [InlineData("AddServerSideBlazor", "Blazor Server", "Interactive Server")]
    [InlineData("AddRazorComponents", "Blazor Web App", "Static SSR")]
    [InlineData("WebAssemblyHostBuilder", "Standalone WebAssembly", "Standalone WebAssembly")]
    public void ClassifiesHostingAndDefaultRenderMode(string registration, string hosting, string mode)
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"/>");
        temp.Write("Program.cs", registration + "();");
        temp.Write("Page.razor", "@page \"/\"");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        Assert.Equal(hosting, Assert.Single(model.Projects).HostingModel);
        Assert.Equal(mode, Assert.Single(model.Components).EffectiveRenderMode);
    }

    [Fact]
    public void InstanceRenderModePropagatesToRoutes()
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"/>");
        temp.Write("Program.cs", "builder.Services.AddRazorComponents();");
        temp.Write("App.razor", "<Routes @rendermode=\"InteractiveAuto\" />");
        temp.Write("Routes.razor", "<h1>Routes</h1>");
        temp.Write("Page.razor", "@page \"/\"");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        Assert.Equal("Interactive Auto", model.Components.Single(c => c.Name == "Page").EffectiveRenderMode);
    }

    [Fact]
    public void NavigationResolvesRoutesDeclaredLaterInSourceOrder()
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"/>");
        temp.Write("A.razor", "@page \"/a\"\n<a href=\"/z\">Go</a>");
        temp.Write("Z.razor", "@page \"/z\"");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        Assert.Contains(model.Relationships, r => r.Kind == "navigation" && r.From == "component:App:A");
        Assert.DoesNotContain(model.Diagnostics, d => d.Code == "UNKNOWN_ROUTE");
    }
}
