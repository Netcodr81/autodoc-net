namespace BlazorWasm.Services;

public sealed class GreetingService
{
    public string Greet(string name) => $"Hello, {name}!";
}
