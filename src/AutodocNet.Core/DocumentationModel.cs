namespace AutodocNet.Core;

/// <summary>Collects the source-derived entities, relationships, and diagnostics for a documentation site.</summary>
public sealed class DocumentationModel
{
    /// <summary>Gets or sets the site title.</summary>
    public string Title { get; set; } = "Project documentation";
    /// <summary>Gets or sets the source root used to resolve guides and assets.</summary>
    public string Root { get; set; } = "";
    /// <summary>Gets the selected project and its discovered project references.</summary>
    public List<ProjectInfo> Projects { get; } = [];
    /// <summary>Gets the discovered Razor and C# components.</summary>
    public List<ComponentInfo> Components { get; } = [];
    /// <summary>Gets the discovered service types and registrations.</summary>
    public List<ServiceInfo> Services { get; } = [];
    /// <summary>Gets the routes derived from components.</summary>
    public List<RouteInfo> Routes { get; } = [];
    /// <summary>Gets the directed relationships between documented entities.</summary>
    public List<Relationship> Relationships { get; } = [];
    /// <summary>Gets warnings and other messages produced during analysis or rendering.</summary>
    public List<Diagnostic> Diagnostics { get; } = [];
    /// <summary>Gets the Markdown guides included in the site.</summary>
    public List<Guide> Guides { get; } = [];
    /// <summary>Gets the JavaScript interop calls found in source.</summary>
    public List<InteropInfo> Interop { get; } = [];
}

/// <summary>Describes a project and its source files and project references.</summary>
public sealed class ProjectInfo
{
    /// <summary>Gets or sets the project identifier used in model relationships.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the project name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the project file path.</summary>
    public string Path { get; set; } = "";
    /// <summary>Gets or sets the hosting model inferred from source.</summary>
    public string HostingModel { get; set; } = "Unknown";
    /// <summary>Gets the paths of project references included in the analysis.</summary>
    public List<string> References { get; } = [];
    /// <summary>Gets references that were missing or outside the selected solution.</summary>
    public List<string> ExternalReferences { get; } = [];
    /// <summary>Gets the C# and Razor source paths selected for analysis.</summary>
    public List<string> Sources { get; } = [];
}

/// <summary>Describes a component and the evidence collected from its source.</summary>
public sealed class ComponentInfo
{
    /// <summary>Gets or sets the component identifier used in relationships.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the component's unqualified name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the declared or inferred namespace.</summary>
    public string Namespace { get; set; } = "";
    /// <summary>Gets or sets the containing project identifier.</summary>
    public string Project { get; set; } = "";
    /// <summary>Gets or sets the source documentation summary.</summary>
    public string Summary { get; set; } = "";
    /// <summary>Gets or sets the render mode explicitly declared on the component.</summary>
    public string ExplicitRenderMode { get; set; } = "";
    /// <summary>Gets or sets the render mode inferred for the component.</summary>
    public string EffectiveRenderMode { get; set; } = "Unknown";
    /// <summary>Gets or sets the source of the effective render-mode decision.</summary>
    public string ModeEvidence { get; set; } = "";
    /// <summary>Gets or sets the declared layout name.</summary>
    public string Layout { get; set; } = "";
    /// <summary>Gets or sets the declared base class.</summary>
    public string BaseClass { get; set; } = "";
    /// <summary>Gets or sets the component's source location.</summary>
    public SourceLocation Source { get; set; } = new();
    /// <summary>Gets the component's discovered members.</summary>
    public List<MemberInfo> Members { get; } = [];
    /// <summary>Gets the component's route templates.</summary>
    public List<string> Routes { get; } = [];
    /// <summary>Gets the names of components used in its markup.</summary>
    public List<string> Usages { get; } = [];
    /// <summary>Gets the names of injected service types.</summary>
    public List<string> Injects { get; } = [];
    /// <summary>Gets the navigation targets found in source.</summary>
    public List<string> Navigation { get; } = [];
    /// <summary>Gets normalized render modes declared on component instances, keyed by component name.</summary>
    public Dictionary<string, string> UsageModes { get; } = [];
    /// <summary>Gets the original instance render-mode expressions, keyed by component name.</summary>
    public Dictionary<string, string> UsageModeDetails { get; } = [];
}

/// <summary>Describes a property, field, or method found on a component or service.</summary>
public sealed class MemberInfo
{
    /// <summary>Gets or sets the member name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the declared type or method return type.</summary>
    public string Type { get; set; } = "";
    /// <summary>Gets or sets the source-derived member signature.</summary>
    public string Signature { get; set; } = "";
    /// <summary>Gets or sets the member kind, such as property, field, or method.</summary>
    public string Kind { get; set; } = "";
    /// <summary>Gets or sets the XML documentation summary.</summary>
    public string Summary { get; set; } = "";
    /// <summary>Gets or sets whether the member is public or treated as a component parameter.</summary>
    public bool Public { get; set; }
    /// <summary>Gets or sets whether the member is a non-cascading component parameter.</summary>
    public bool Parameter { get; set; }
    /// <summary>Gets or sets whether the member has a cascading attribute.</summary>
    public bool Cascading { get; set; }
    /// <summary>Gets or sets whether the member type is recognized as a callback.</summary>
    public bool Callback { get; set; }
    /// <summary>Gets or sets the member's source location.</summary>
    public SourceLocation Source { get; set; } = new();
}

/// <summary>Describes a service type, its registrations, and its consumers.</summary>
public sealed class ServiceInfo
{
    /// <summary>Gets or sets the service identifier used in relationships.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the service's unqualified name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets or sets the containing project identifier.</summary>
    public string Project { get; set; } = "";
    /// <summary>Gets or sets the source documentation summary.</summary>
    public string Summary { get; set; } = "";
    /// <summary>Gets or sets the service's source location.</summary>
    public SourceLocation Source { get; set; } = new();
    /// <summary>Gets descriptions of registrations found in source.</summary>
    public List<string> Registrations { get; } = [];
    /// <summary>Gets names of types or components that consume the service.</summary>
    public List<string> Consumers { get; } = [];
    /// <summary>Gets the service's discovered members.</summary>
    public List<MemberInfo> Members { get; } = [];
}

/// <summary>Describes a route associated with a component.</summary>
public sealed class RouteInfo
{
    /// <summary>Gets or sets the route identifier used in relationships.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the route template.</summary>
    public string Template { get; set; } = "";
    /// <summary>Gets or sets the target component identifier.</summary>
    public string Component { get; set; } = "";
    /// <summary>Gets or sets the containing project identifier.</summary>
    public string Project { get; set; } = "";
    /// <summary>Gets or sets the target component's effective render mode.</summary>
    public string RenderMode { get; set; } = "Unknown";
    /// <summary>Gets or sets the source location of the component.</summary>
    public SourceLocation Source { get; set; } = new();
    /// <summary>Gets the parameter names extracted from the route template.</summary>
    public List<string> Parameters { get; } = [];
}

/// <summary>Represents a directed, typed relationship between documented entities.</summary>
public sealed class Relationship
{
    /// <summary>Gets or sets the source entity identifier.</summary>
    public string From { get; set; } = "";
    /// <summary>Gets or sets the destination entity identifier.</summary>
    public string To { get; set; } = "";
    /// <summary>Gets or sets the relationship kind.</summary>
    public string Kind { get; set; } = "";
    /// <summary>Gets or sets the source evidence supporting the relationship.</summary>
    public string Evidence { get; set; } = "";
    /// <summary>Gets or sets whether the relationship was inferred rather than directly recorded.</summary>
    public bool Inferred { get; set; }
}

/// <summary>Represents a Markdown guide included in the documentation site.</summary>
public sealed class Guide
{
    /// <summary>Gets or sets the guide identifier.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets the display title.</summary>
    public string Title { get; set; } = "";
    /// <summary>Gets or sets the source path, normally relative to the model root.</summary>
    public string Path { get; set; } = "";
    /// <summary>Gets or sets the Markdown source.</summary>
    public string Body { get; set; } = "";
    /// <summary>Gets or sets the guide's ordering key.</summary>
    public int Order { get; set; } = int.MaxValue;
}

/// <summary>Describes a JavaScript interop invocation found in source.</summary>
public sealed class InteropInfo
{
    /// <summary>Gets or sets the containing project identifier.</summary>
    public string Project { get; set; } = "";
    /// <summary>Gets or sets the component or file associated with the invocation.</summary>
    public string Owner { get; set; } = "";
    /// <summary>Gets or sets the invocation method name.</summary>
    public string Kind { get; set; } = "";
    /// <summary>Gets or sets the source-derived JavaScript target.</summary>
    public string Target { get; set; } = "";
    /// <summary>Gets or sets the invocation's source location.</summary>
    public SourceLocation Source { get; set; } = new();
}

/// <summary>Describes an analysis or rendering message and its source location.</summary>
public sealed class Diagnostic
{
    /// <summary>Gets or sets the diagnostic code.</summary>
    public string Code { get; set; } = "";
    /// <summary>Gets or sets the human-readable message.</summary>
    public string Message { get; set; } = "";
    /// <summary>Gets or sets the severity, such as warning or info.</summary>
    public string Severity { get; set; } = "warning";
    /// <summary>Gets or sets the associated source location.</summary>
    public SourceLocation Source { get; set; } = new();
}

/// <summary>Identifies a file and a one-based line number, when known.</summary>
public sealed class SourceLocation
{
    /// <summary>Gets or sets the source file path.</summary>
    public string File { get; set; } = "";
    /// <summary>Gets or sets the one-based line number; zero indicates an unspecified line.</summary>
    public int Line { get; set; }
}

/// <summary>Specifies command-line overrides and the working directory for analysis.</summary>
public sealed class AnalysisOptions
{
    /// <summary>Gets or sets the directory used to resolve relative input paths.</summary>
    public string? WorkingDirectory { get; set; }
    /// <summary>Gets or sets the selected project path.</summary>
    public string? Project { get; set; }
    /// <summary>Gets or sets the selected solution path.</summary>
    public string? Solution { get; set; }
    /// <summary>Gets or sets the configuration file path.</summary>
    public string? Config { get; set; }
    /// <summary>Gets or sets the output directory override.</summary>
    public string? Output { get; set; }
    /// <summary>Gets or sets the site title override.</summary>
    public string? Name { get; set; }
    /// <summary>Gets guide inclusion globs that override configured inclusion globs when nonempty.</summary>
    public List<string> Docs { get; } = [];
    /// <summary>Gets additional guide exclusion globs.</summary>
    public List<string> Exclude { get; } = [];
    /// <summary>Gets or sets whether informational diagnostics are printed.</summary>
    public bool Verbose { get; set; }
    /// <summary>Gets or sets whether the output directory is emptied before generation.</summary>
    public bool Clean { get; set; }
}

/// <summary>Specifies the title and path of an explicitly configured guide.</summary>
public sealed class GuideOptions
{
    /// <summary>Gets or sets the guide title; an empty title uses the file name.</summary>
    public string Title { get; set; } = "";
    /// <summary>Gets or sets the guide path.</summary>
    public string Path { get; set; } = "";
}

/// <summary>Contains settings loaded from the optional JSON configuration file.</summary>
public sealed class DocumentationConfig
{
    /// <summary>Gets or sets the default site title.</summary>
    public string? Title { get; set; }
    /// <summary>Gets or sets the default output directory.</summary>
    public string? Output { get; set; }
    /// <summary>Gets or sets the Markdown inclusion globs.</summary>
    public List<string> Docs { get; set; } = [];
    /// <summary>Gets or sets the Markdown exclusion globs.</summary>
    public List<string> Exclude { get; set; } = [];
    /// <summary>Gets or sets explicitly ordered guides.</summary>
    public List<GuideOptions> Guides { get; set; } = [];
}
