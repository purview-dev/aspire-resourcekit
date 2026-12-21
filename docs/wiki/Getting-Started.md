# Getting started

This guide walks through a minimal host + resource setup using source generation. It assumes you have
an Aspire AppHost project and a service project ready to compose.

> [!TIP]
> For a quick jump across lifecycle concepts, see [Lifecycle: Build vs Configure](concepts/Lifecycle-Build-Configure.md)
> and [Enablement](concepts/Enablement.md).

## Install the package

> [!IMPORTANT]
> `Purview.Aspire.ResourceKit` targets **.NET 10** and **.NET 11** on **Aspire 17**, so the AppHost
> project must be on `net10.0` or `net11.0` and reference Aspire 17. Anything older is unsupported.
> See [Versioning and compatibility](project/Versioning.md#supported-target-frameworks).

Install the `Purview.Aspire.ResourceKit` package in your AppHost project.

```bash
dotnet add package Purview.Aspire.ResourceKit
```

> [!TIP]
> ResourceKit publishes [Agent Skills](https://agentskills.io/) so a coding agent knows these
> patterns. They are not shipped in the package - install them explicitly with
> `npx skills add purview-dev/aspire-resourcekit`. See [Agent Skills](project/Agent-Skills.md).

## Define a host kit

Create a partial class and annotate it with `[HostKit]`.

```csharp
using Purview.Aspire.ResourceKit;

[HostKit]
partial class ShopHostKit;
```

## Define one or more resources

Create a partial resource class per resource and annotate it with `[ResourceDefinition]`.

```csharp
using Aspire.Hosting.Dotnet;
using Purview.Aspire.ResourceKit;

[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
partial class ApiResourceKit;
```

> [!NOTE]
> Project resources use Aspire 17 Project V2:
> `[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]`. With no
> override, `BuildResource` is generated as `AddDotnetProject(Name, "../Api/Api.csproj")`. SG0018
> validates the path in a hand-written override, SG0044 reports one that only repeats the generated
> call, SG0019 validates an explicit base, and SG0041 reports a `ProjectPath` on a non-V2 resource.
> Aspire 13 and the legacy `Projects.*` / `AddProject<T>` form are not supported (removed in version
> 3.0). See [Project Resources](concepts/Project-Resources.md#migrating-from-aspire-13) for the upgrade
> steps.

### Choose an attribute style

You have two valid styles:

- **Generic style**: `[ResourceDefinition<TResource>(...)]`
  - Preferred for most cases.
  - Do not declare an explicit base type.
- **Non-generic style**: `[ResourceDefinition(...)]`
  - Requires an explicit compatible base type that provides the resource type.

Example non-generic style:

```csharp
[ResourceDefinition("api")]
partial class ApiResourceKit : ResourceKitBase<DotnetProjectResource>
{
    protected override IResourceBuilder<DotnetProjectResource> BuildResource(IDistributedApplicationBuilder builder)
        => builder.AddDotnetProject(Name, "../Api/Api.csproj");
}
```

Avoid mixing both styles on the same class. See [Attributes Reference](reference/Attributes-Reference.md) for
the full rules.

## Register generated wiring in AppHost

Call the generated extension method from your AppHost entry point.

```csharp
var builder = DistributedApplication.CreateBuilder(args);
builder.AddAspireResourceKit();
```

The method name can be customized with `HostKitAttribute.ExtensionMethodName`.

## Extend generated typed options

ResourceKit generates typed options as nested `sealed partial` classes, so you can extend them with
your own settings. Host options are extended on the host kit; resource options are extended on each
resource kit.

```csharp
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
sealed partial class ApiResourceKit
{
    partial class ApiResourceKitOptions
    {
        public string PublishEnvironmentVariableName { get; set; } = "PUBLISH_MARKER";
    }
}
```

See [Configuration and Options](Configuration-and-Options.md) for the full pattern.

## Understand Build vs Configure

ResourceKit has two lifecycle pairs:

- `Build` / `BuildResource(...)` builds the resource itself.
- `Configure` / `ConfigureResource()` wires resources together after build.

Think of it as:

- **Build phase**: create each resource.
- **Configure phase**: connect the created resources.

See [Lifecycle: Build vs Configure](concepts/Lifecycle-Build-Configure.md) and
[Enablement](concepts/Enablement.md) before adding cross-resource dependencies.

## Expand incrementally

A common progression:

- Start with one resource kit class.
- Add more resource kit classes as the AppHost grows.
- Use generated options to toggle resources for local/dev/test scenarios.
- Split a parent resource and its children (VNET/subnets, server/databases, storage/containers) into
  separate kits with `Parent = typeof(TParentKit)`.

For configuration details, continue with [Configuration and Options](Configuration-and-Options.md).
For hierarchies, see [Parent and child resource kits](concepts/Hierarchies.md).