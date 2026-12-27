namespace BlazorServer.Services;

/// <summary>Creates a greeting for the legacy server fixture.</summary>
public sealed class GreetingService
{
    public string Greet(string name) => $"Hello, {name}!";
}
