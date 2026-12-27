namespace Shared;

/// <summary>Small deterministic service shared by fixture projects.</summary>
public sealed class FixtureMessage
{
    public string GetMessage() => "Hello from Shared";
}
