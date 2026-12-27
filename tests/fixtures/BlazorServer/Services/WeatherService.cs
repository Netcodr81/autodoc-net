namespace BlazorServer.Services;

/// <summary>Returns deterministic weather data for the legacy Server fixture.</summary>
public sealed class WeatherService
{
    public string GetForecast() => "Sunny, 21 C";
}
