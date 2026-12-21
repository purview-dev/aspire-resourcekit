# Aspire Resource Kit

[![NuGet version](https://img.shields.io/nuget/v/Purview.Aspire.ResourceKit.svg)](https://www.nuget.org/packages/Purview.Aspire.ResourceKit)
[![Release](https://github.com/purview-dev/aspire-resourcekit/actions/workflows/release.yml/badge.svg)](https://github.com/purview-dev/aspire-resourcekit/actions/workflows/release.yml)

`Purview.Aspire.ResourceKit` is a source-generator-powered framework for structuring .NET Aspire AppHost resource composition as strongly typed, test-friendly classes.

If your AppHost is getting bigger, this helps you keep resource setup maintainable and discoverable by moving composition into focused resource classes and generating the plumbing for you.

> [!IMPORTANT]
> **Version 3.0 breaking change: Aspire 13 support has been removed.** Requires **.NET 10** (or
> .NET 11) and **Aspire 17**. The package ships `net10.0` and `net11.0` assets - there is no `net8.0`
> or `net9.0` asset. A .NET 10 AppHost resolves the `net10.0` asset; a .NET 11 AppHost resolves the
> `net11.0` asset.
>
> The Aspire 13 project resource form is gone too: `[ResourceDefinition<Projects.X>]` and
> `AddProject<T>` now report SG0016. Migrate project kits to
> `[ResourceDefinition<DotnetProjectResource>(..., ProjectPath = "...")]` with `AddDotnetProject` (see
> [Project resources](docs/wiki/concepts/Project-Resources.md#migrating-from-aspire-13)). For the full
> upgrade steps, see [Upgrading to 3.0](docs/wiki/project/Release-Notes.md#upgrading-to-30) and
> [Versioning and compatibility](docs/wiki/project/Versioning.md#supported-target-frameworks).
>
> For what changed, see the [changelog](CHANGELOG.md) and [release notes](docs/wiki/project/Release-Notes.md).

> [!TIP]
> **Lifecycle quick links**
>
> - Build vs Configure guidance: [`docs/wiki/concepts/Lifecycle-Build-Configure.md`](docs/wiki/concepts/Lifecycle-Build-Configure.md)
> - Parent/child resource kits: [`docs/wiki/concepts/Hierarchies.md`](docs/wiki/concepts/Hierarchies.md)
> - Runtime enablement and run modes (`Mode` + `IsEnabled` + `IsResourceEnabled(...)`): [`docs/wiki/concepts/Enablement.md`](docs/wiki/concepts/Enablement.md)

**Documentation:** [Aspire ResourceKit documentation](https://purview.dev/docs/aspire-resourcekit/)

## Why teams use it

- **Cleaner AppHost code** with resource logic split into dedicated classes.
- **Strong typing + IntelliSense** instead of stringly-typed setup, including typed project, app and
  file/directory paths (`AppHostProjects`) for .NET, Vite, npm and other referenced paths.
- **Generated wiring** for host/resource options and registration.
- **Parent/child resource hierarchies** for VNETs and subnets, SQL servers and databases, Service Bus
  namespaces and topics/queues/subscriptions, or storage accounts and containers (issue #57).
- **Predictable lifecycle** (`Build` then `Configure`) for inter-resource dependencies.
- **Hierarchical kits** so a parent resource can own child kits, with typed `Parent` access, parent-first
  build ordering, inherited enablement, and nested options.
- **Testability** with options overrides and isolated resource composition.

## Quick example

```csharp
using Aspire.Hosting;
using Aspire.Hosting.Dotnet;
using Purview.Aspire.ResourceKit;

[HostKit]
partial class ShopHostKit;

// Aspire 17 Project V2: BuildResource is generated as AddDotnetProject(Name, ProjectPath).
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
partial class ApiResourceKit;

var builder = DistributedApplication.CreateBuilder(args);
builder.AddAspireResourceKit();
```

The extension method name is generated from your host metadata; in this repository sample it is `AddAspireResourceKit()`.

`ProjectPath` is validated against `AddDotnetProject` by SG0018. The package targets Aspire 17. See
[Project resources](docs/wiki/concepts/Project-Resources.md).

> [!TIP]
> **Agent skills for your coding agent**
>
> This repository authors [Agent Skills](https://agentskills.io/) describing ResourceKit — declaring a
> `[HostKit]` and resource kits, the generated options and run modes, test fixtures, and what each
> `SG00xx` diagnostic means.
>
> They are **not** shipped in the NuGet package, and nothing copies them into your repository on build.
> The skills CLI clones the git repository and installs them into your agent's own skill directory:
>
> ```bash
> npx skills add purview-dev/aspire-resourcekit
> ```
>
> Append `#<ref>` to pin a commit or tag. The CLI records the installed set in `skills-lock.json`, so it
> can be restored later with `npx skills experimental_install`.

## Lifecycle mental model

ResourceKit has two layers of lifecycle methods:

- `Build` / `BuildResource(...)`: **construct this resource** (`AddDotnetProject`, `AddRedis`, etc.).
- `Configure` / `ConfigureResource()`: **attach resources to each other** (references, bindings, cross-resource wiring).

Enablement is evaluated *before* resource construction:

- `Mode` selects which AppHost execution a kit participates in (`All`, `LocalDevelopment`, `Run`, `Publish`). It is configured through the generated options and can be declared on `[HostKit]`/`[ResourceDefinition]`.
- `IsEnabled` is the persisted toggle (typically from generated options) and the single member consumers need to check.
- `IsResourceEnabled(builder)` is the runtime hook used by `Build` to decide whether this resource should run now.
- If any gate excludes the resource, both `BuildResource(...)` and `ConfigureResource()` are skipped for that resource.
- A child kit is also disabled when any ancestor is disabled; an ancestor-disabled kit never runs a
  descendant's `IsResourceEnabled` hook.

Use `Mode` for publish-only or local-development-only resources, and `IsResourceEnabled(builder)` when enablement depends on runtime state beyond an execution mode (environment probes, dynamic configuration).

## What gets generated

From your `[HostKit]` and `[ResourceDefinition]` declarations, ResourceKit generates:

- a host resource base class,
- typed parent/child properties and constructors for hierarchical kits,
- host + per-resource options (when enabled), including nested child options,
- typed resource groups (`[ResourceGroup]`, `[InGroup<TGroup>]`) that switch sets of resources on or off and nest them in the dashboard — a group is a namespace-scope partial class declared with the same accessibility as the host kit (SG0045, SG0046),
- named dashboard URLs (`[ResourceUrl]`, `[EndpointUrl]`) that options can override,
- an AppHost extension method to build/configure/register your host kit,
- typed resource names and project, app and file/directory paths (`AppHostProjects`) from
  `ResourceKitProject` / `ResourceKitPath` / `ResourceKitName` items, emitted by an MSBuild target
  rather than the generator.

## Documentation

- [Homepage](https://purview.dev/projects/aspire-resourcekit/)
- [Documentation](https://purview.dev/docs/aspire-resourcekit/)
- [Getting started](docs/wiki/Getting-Started.md)
- [Upgrading to 3.0 (Aspire 17 only)](docs/wiki/project/Release-Notes.md#upgrading-to-30)
- [Configuration and options](docs/wiki/Configuration-and-Options.md)
- [Parent and child resource kits](docs/wiki/concepts/Hierarchies.md)
- [Resource groups and dashboard URLs](docs/wiki/concepts/Groups-and-URLs.md)
- [Diagnostics and troubleshooting](docs/wiki/reference/Diagnostics.md)
- [Examples: generated vs manual](docs/wiki/Examples.md)
- [Release notes](docs/wiki/project/Release-Notes.md)
- [Versioning and compatibility](docs/wiki/project/Versioning.md)
- [.NET 11 toolchain and feature adoption](docs/wiki/project/Toolchain.md)
- [Changelog](CHANGELOG.md)
- NuGet package deep dive (API and generator behavior): [`src/src/ResourceKit/Sdk/README.md`](src/src/ResourceKit/Sdk/README.md)
- Workspace notes for contributors: [`src/README.md`](src/README.md)

## Repository layout

- `src/src/ResourceKit` — runtime package source.
- `src/src/SourceGeneration` — Roslyn source generator.
- `src/src/Example.*` — sample Aspire applications.
- `src/tests/*` — unit and integration tests.
