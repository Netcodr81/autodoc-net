using AutodocNet.Core;
using Xunit;

namespace AutodocNet.Tests;

/// <summary>Exercises source-derived service registrations, consumers, and interop calls.</summary>
public sealed class DependencyAnalyzerTests
{
    [Fact]
    public void ExtractsRegistrationsConsumersAndInteropFromSource()
    {
        using var temp = new TempProject();
        temp.Write("App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"/>");
        temp.Write("Program.cs", """
var builder = WebApplication.CreateBuilder();
builder.Services.AddScoped<IWeatherService, WeatherService>();
""");
        temp.Write("Page.razor", """
@page "/"
@inject IWeatherService Weather
@code { private async Task Run() { await JS.InvokeVoidAsync("weather.refresh"); } }
""");
        var model = DocumentationAnalyzer.Analyze(new AnalysisOptions { Project = temp.Path("App.csproj"), WorkingDirectory = temp.Root });
        var service = Assert.Single(model.Services, s => s.Name == "IWeatherService");
        Assert.Contains("AddScoped<IWeatherService, WeatherService>", service.Registrations);
        Assert.Contains("Page", service.Consumers);
        Assert.Contains(model.Interop, x => x.Target == "weather.refresh");
        Assert.Contains(model.Relationships, r => r.Kind == "implementation");
    }
}
