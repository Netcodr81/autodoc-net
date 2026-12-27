namespace AutodocNet.Core;

public sealed class DocumentationModel
{
    public string Title { get; set; } = "Project documentation";
    public string Root { get; set; } = "";
    public List<ProjectInfo> Projects { get; } = [];
    public List<ComponentInfo> Components { get; } = [];
    public List<ServiceInfo> Services { get; } = [];
    public List<RouteInfo> Routes { get; } = [];
    public List<Relationship> Relationships { get; } = [];
    public List<Diagnostic> Diagnostics { get; } = [];
    public List<Guide> Guides { get; } = [];
    public List<InteropInfo> Interop { get; } = [];
}

public sealed class ProjectInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string HostingModel { get; set; } = "Unknown";
    public List<string> References { get; } = [];
    public List<string> ExternalReferences { get; } = [];
    public List<string> Sources { get; } = [];
}

public sealed class ComponentInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Namespace { get; set; } = "";
    public string Project { get; set; } = "";
    public string Summary { get; set; } = "";
    public string ExplicitRenderMode { get; set; } = "";
    public string EffectiveRenderMode { get; set; } = "Unknown";
    public string ModeEvidence { get; set; } = "";
    public string Layout { get; set; } = "";
    public string BaseClass { get; set; } = "";
    public SourceLocation Source { get; set; } = new();
    public List<MemberInfo> Members { get; } = [];
    public List<string> Routes { get; } = [];
    public List<string> Usages { get; } = [];
    public List<string> Injects { get; } = [];
    public List<string> Navigation { get; } = [];
    public Dictionary<string, string> UsageModes { get; } = [];
    public Dictionary<string, string> UsageModeDetails { get; } = [];
}

public sealed class MemberInfo
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Signature { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Summary { get; set; } = "";
    public bool Public { get; set; }
    public bool Parameter { get; set; }
    public bool Cascading { get; set; }
    public bool Callback { get; set; }
    public SourceLocation Source { get; set; } = new();
}

public sealed class ServiceInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Project { get; set; } = "";
    public string Summary { get; set; } = "";
    public SourceLocation Source { get; set; } = new();
    public List<string> Registrations { get; } = [];
    public List<string> Consumers { get; } = [];
    public List<MemberInfo> Members { get; } = [];
}

public sealed class RouteInfo
{
    public string Id { get; set; } = "";
    public string Template { get; set; } = "";
    public string Component { get; set; } = "";
    public string Project { get; set; } = "";
    public string RenderMode { get; set; } = "Unknown";
    public SourceLocation Source { get; set; } = new();
    public List<string> Parameters { get; } = [];
}

public sealed class Relationship
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Evidence { get; set; } = "";
    public bool Inferred { get; set; }
}

public sealed class Guide
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Path { get; set; } = "";
    public string Body { get; set; } = "";
    public int Order { get; set; } = int.MaxValue;
}

public sealed class InteropInfo
{
    public string Project { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Target { get; set; } = "";
    public SourceLocation Source { get; set; } = new();
}

public sealed class Diagnostic
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public string Severity { get; set; } = "warning";
    public SourceLocation Source { get; set; } = new();
}

public sealed class SourceLocation
{
    public string File { get; set; } = "";
    public int Line { get; set; }
}

public sealed class AnalysisOptions
{
    public string? WorkingDirectory { get; set; }
    public string? Project { get; set; }
    public string? Solution { get; set; }
    public string? Config { get; set; }
    public string? Output { get; set; }
    public string? Name { get; set; }
    public List<string> Docs { get; } = [];
    public List<string> Exclude { get; } = [];
    public bool Verbose { get; set; }
    public bool Clean { get; set; }
}

public sealed class GuideOptions
{
    public string Title { get; set; } = "";
    public string Path { get; set; } = "";
}

public sealed class DocumentationConfig
{
    public string? Title { get; set; }
    public string? Output { get; set; }
    public List<string> Docs { get; set; } = [];
    public List<string> Exclude { get; set; } = [];
    public List<GuideOptions> Guides { get; set; } = [];
}
