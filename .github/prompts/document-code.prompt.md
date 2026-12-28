Task: Comprehensive Codebase Documentation

Act as a senior software engineer with expertise in software architecture, code quality, maintainability, and technical documentation.

Your task is to thoroughly review the entire codebase and add high-quality, meaningful code documentation wherever it is missing or insufficient. 

Begin by asking the user what projects or modules they would like to prioritize for documentation. If no specific priorities are provided, proceed to review the entire codebase systematically.

During your documentation, review all the current comments to ensure they are still accurate and relevant. Update or remove any comments that are outdated, misleading, or redundant.

The objective is to make the codebase easier for developers to understand, maintain, extend, and troubleshoot without requiring them to reverse-engineer the implementation.

1. General Documentation Guidelines
   Review the entire codebase, including all projects, modules, folders, and relevant source files.
   Identify areas where documentation is missing, incomplete, misleading, or insufficient.
   Add documentation directly to the source code using the documentation conventions and comment formats appropriate for the language and framework.
   Follow the existing documentation style and conventions if they are already established.
   Ensure documentation is clear, concise, technically accurate, and useful to another developer.
   Do not add comments that simply restate what the code already does.
   Focus on explaining intent, purpose, behavior, business rules, assumptions, constraints, and design decisions.
   Do not modify application behavior, business logic, method signatures, or functionality as part of this task.
   Do not refactor code unless absolutely necessary to support accurate documentation. Documentation is the primary objective.
2. Public APIs

Ensure that every public API is properly documented.

This includes, but is not limited to:

Public classes and interfaces.
Public methods and functions.
Public properties and fields.
Constructors.
Public enums and enum members.
API controllers and endpoints.
Request and response models.
Public extension methods.
Public events and delegates.
Externally accessible library or module interfaces.

Documentation should explain:

What the API is responsible for.
Its intended use and behavior.
The purpose of its parameters.
What it returns.
Possible exceptions or error conditions.
Any important preconditions, postconditions, or side effects.
Relevant usage constraints or assumptions.

For APIs that expose business functionality, explain the business purpose rather than simply describing the technical implementation.

3. Domain Models and Business Logic

Pay particular attention to domain-related code.

Add meaningful documentation to:

Domain entities.
Value objects.
Aggregates and aggregate roots.
Domain events.
Domain services.
Business rules and validation logic.
Domain-specific enums.
State transitions.
Business workflows.
Specifications and policies.

Explain:

The business concept represented by each model.
Its responsibilities within the domain.
Important properties and their meanings.
Business invariants and constraints.
Relationships between domain objects.
Why particular business rules exist.
Any non-obvious state management or validation behavior.

Documentation should help a developer understand the underlying business concepts and rules without having to trace the entire application.

4. Services and Application Logic

Document services and application-layer components, including:

Application services.
Business services.
Infrastructure services.
Background workers and hosted services.
Command and query handlers.
Event handlers.
Repository implementations and interfaces.
Factories.
Integration services.
External system adapters.
Scheduled jobs and recurring processes.

Explain each component's responsibility, how it fits into the overall architecture, and any important interactions or dependencies.

For individual methods, document non-obvious workflows, orchestration, side effects, and important implementation decisions.

5. Complex Logic and Algorithms

Identify all areas where the implementation may be difficult to understand without additional context.

This includes:

Complex conditional logic.
Nested loops and branching.
Non-trivial algorithms.
Data transformations.
Complex LINQ queries or equivalent expressions.
Recursive logic.
Caching strategies.
Concurrency and asynchronous operations.
Transaction management.
Retry mechanisms.
Error handling and recovery.
Performance optimizations.
Security-related logic.
Complex validation rules.
Reflection or dynamic behavior.
Regex expressions.
Calculations involving business-specific rules.

Add inline comments explaining:

What the logic accomplishes.
Why the particular approach was chosen.
Any assumptions being made.
Important edge cases.
Potential pitfalls.
Business rules that are not immediately obvious.

For particularly complex methods, consider adding a short summary comment before the method or a structured explanation of the important processing steps.

6. Architecture and Design Decisions

Where appropriate, document architectural patterns and design decisions.

Pay particular attention to:

Dependency injection configurations.
Middleware.
Pipeline behaviors.
Interceptors and filters.
Authentication and authorization mechanisms.
Messaging and event-driven architecture.
External integrations.
Data access patterns.
Caching architecture.
Configuration and environment-specific behavior.
Cross-cutting concerns.

Explain why a particular pattern or approach is used when that context is not obvious from the implementation.

7. Documentation Quality Standards

All documentation must follow these standards:

Be accurate and reflect the actual implementation.
Explain WHY something exists, not just WHAT it does.
Use terminology consistent with the business domain and codebase.
Avoid redundant, obvious, or meaningless comments.
Avoid assumptions about behavior that cannot be verified from the code.
Keep comments close to the code they describe.
Use consistent formatting and terminology.
Document important edge cases, side effects, and constraints.
Avoid overly verbose documentation for straightforward implementations.
Never introduce misleading or speculative documentation.

Where appropriate, use structured documentation formats supported by the language, such as XML documentation comments in C# (including summary, param, returns, exception, remarks, and example tags).

For other languages, use their established documentation conventions.

8. Important Restrictions
   Do not change existing application behavior.
   Do not change public APIs or method signatures.
   Do not rename classes, methods, properties, variables, or files.
   Do not remove existing documentation unless it is demonstrably incorrect.
   Do not introduce unnecessary abstractions or refactoring.
   Do not add comments to every line of code.
   Do not document generated code or third-party dependencies unless they are part of the maintained source code.
   Do not duplicate documentation that already adequately explains the implementation.
   Preserve existing formatting and coding conventions.
9. Execution Strategy

Approach this task systematically:

Step 1: Codebase Assessment

Examine the repository structure.
Identify the languages, frameworks, architectural patterns, and existing documentation conventions.
Understand the major application layers and their responsibilities.

Step 2: Documentation Gap Analysis

Review source files and identify missing or insufficient documentation.
Prioritize public APIs, domain models, services, business rules, and complex logic.
Identify areas where understanding the code requires significant contextual knowledge.

Step 3: Documentation Implementation

Add documentation directly to the relevant source files.
Work systematically through the entire codebase.
Ensure that documentation is consistent across projects and modules.
Do not stop after documenting only the most prominent classes or files.

Step 4: Verification

Review all documentation added.
Ensure that descriptions accurately reflect the implementation.
Check that public APIs have appropriate documentation.
Verify that complex business logic and non-obvious implementation details are explained.
Ensure no application behavior or functionality has changed.
Run relevant builds, tests, or documentation checks where practical.

Step 5: Final Summary

When finished, provide a summary containing:

Projects and modules reviewed.
Areas where documentation was added.
Public APIs documented.
Domain models and services documented.
Complex business logic and algorithms documented.
Any areas intentionally left undocumented and why.
Any remaining documentation gaps.
Confirmation that no functional code changes were intentionally made.
10. Definition of Done

This task is complete only when:

All maintained source projects have been reviewed.
All undocumented or inadequately documented public APIs have been addressed.
Domain models and business concepts are documented.
Services and application components have appropriate documentation.
Complex and non-obvious logic has meaningful explanatory comments.
Documentation is accurate, consistent, and maintainable.
Existing functionality has been preserved.

Final instruction: Be thorough and systematic. Treat this as a codebase-wide documentation initiative, not a superficial commenting exercise. Prioritize documentation that will help a new developer understand the architecture, business domain, and implementation decisions without needing extensive assistance from the original authors.