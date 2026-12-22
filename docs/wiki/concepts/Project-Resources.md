# Project resources

ResourceKit targets Aspire 17's Project V2 project resource model, with generator and analyzer
validation to catch wiring mistakes:

| Registration | Declaration |
| --- | --- |
| `AddDotnetProject(name, path)`, generated from `ProjectPath` | `[ResourceDefinition<DotnetProjectResource>(ProjectPath = "...")]` |

Aspire 13 and the legacy `Projects.*` / `AddProject<T>` form are not supported (removed in version
3.0); project kits from 2.x need [migrating](#migrating-from-aspire-13).

## Migrating from Aspire 13

Version 3.0 removed Aspire 13 support. An Aspire 13 AppHost and its `[ResourceDefinition<Projects.X>]` /
`AddProject<T>` project kits no longer build:

- The package declares `Aspire.Hosting` 17 as its floor, so the AppHost must target Aspire 17.
- `[ResourceDefinition<Projects.X>]` and any generic type argument implementing `IProjectMetadata` are
  no longer mapped to `ProjectResource`; they report **SG0016** (Error) and block generation.
- `BuildResource` must call `AddDotnetProject`; SG0018 validates the declared `ProjectPath`, and SG0019
  requires an explicit base to resolve to `DotnetProjectResource`.

Before (2.x, Aspire 13.6):

```csharp
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Purview.Aspire.ResourceKit;

[ResourceDefinition<Projects.Example_Service>("api")]
partial class ApiResourceKit
{
    protected override IResourceBuilder<ProjectResource> BuildResource(IDistributedApplicationBuilder builder)
        => builder.AddProject<Projects.Example_Service>(Name);
}
```

After (3.x, Aspire 17 Project V2):

```csharp
using Aspire.Hosting.Dotnet;
using Purview.Aspire.ResourceKit;

// BuildResource is generated as AddDotnetProject(Name, "../Example.Service/Example.Service.csproj").
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Example.Service/Example.Service.csproj")]
partial class ApiResourceKit;
```

If registration needs more than the name and path, keep the override with return type
`IResourceBuilder<DotnetProjectResource>` and call `builder.AddDotnetProject(Name, path)`; with the
non-generic attribute style an explicit base must resolve to `DotnetProjectResource` (SG0019). Declare
paths with `<ResourceKitProject>` so the attribute can use `AppHostProjects.Api.Path`; see
[Typed paths](#typed-paths-apphostprojects).

> [!WARNING]
> **Moving from `Aspire.AppHost.Sdk` 13.6 to `Microsoft.NET.Sdk` drops every `Projects.*` type unless
> you carry the reference over.** `Aspire.AppHost.Sdk` set `IsAspireProjectResource=true` on every
> `<ProjectReference>`, and `Aspire.Hosting.AppHost` generates `Projects.<Name>` only from references
> that carry it; `Microsoft.NET.Sdk` sets no such default. Before changing the SDK, list every
> `<ProjectReference>` that does not say `IsAspireProjectResource="false"`, record its `Include` and its
> `Projects.*` class name, and for each one either convert it to a `<ResourceKitProject>` item plus a
> `ProjectPath`, or keep it with `IsAspireProjectResource="true"`, `ReferenceOutputAssembly="false"` and
> `SkipGetTargetFrameworkProperties="true"` when the registration still needs the `Projects.*` type
> (for example `AddAzureFunctionsProject<T>`).

## Aspire 17 Project V2

Declare the project path on the attribute. That is the only place it needs to be stated:

```csharp
using Aspire.Hosting.Dotnet;
using Purview.Aspire.ResourceKit;

[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Example.Service/Example.Service.csproj")]
partial class ApiResourceKit;
```

The generator emits `ResourceKitBase<THostKit, DotnetProjectResource>` and, because the kit writes no
`BuildResource`, the registration as well:

```csharp
protected override IResourceBuilder<DotnetProjectResource> BuildResource(IDistributedApplicationBuilder builder) =>
    global::Aspire.Hosting.DotnetProjectHostingExtensions.AddDotnetProject(builder, Name, "../Example.Service/Example.Service.csproj");
```

`DotnetProjectResource` implements `IResourceWithEndpoints` and `IResourceWithEnvironment`, so URLs,
references and `WithEnvironment` work as they do for any other resource. Put that configuration in
`ConfigureResource`, which leaves the generated `BuildResource` in place.

`AddDotnetProject` accepts a project file (`.csproj`, `.fsproj`, `.vbproj`), a file-based C# app
(`.cs`), or a directory containing one supported project. `ProjectPath`, `ResourcePath` and
`ResourceKitProject` support all of these forms.

The generated options for a `DotnetProjectResource` kit include Aspire 17's `ProjectResourceOptions`:
`LaunchProfileName`, `ExcludeLaunchProfile` and `ExcludeKestrelEndpoints`, bound from configuration and
passed to `AddDotnetProject`. This lets a test disable launch profiles or Kestrel endpoints without
editing `launchSettings.json`.

Aspire 17 also creates supporting build resources (for example `DotnetProjectBuildResource` and
`ProjectRebuilderResource`) and JavaScript package-installer resources. They are outside the ResourceKit
kit graph, so exclude or ignore them explicitly in dashboard or diagram tooling when you do not want
them shown.

### Writing `BuildResource` yourself

Write the override when registration needs more than the name and path, such as the `configure`
callback of `AddDotnetProject` or a fluent call on the result. ResourceKit then generates nothing, and
SG0018 checks that your override adds the declared path:

```csharp
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Example.Service/Example.Service.csproj")]
partial class ApiResourceKit
{
    protected override IResourceBuilder<DotnetProjectResource> BuildResource(IDistributedApplicationBuilder builder)
        => builder.AddDotnetProject(Name, "../Example.Service/Example.Service.csproj").WithHttpEndpoint();
}
```

An override that only repeats the generated call, `builder.AddDotnetProject(Name, path)`, reports
**SG0044** (info). Its code fix deletes the override. If the attribute doesn't declare the path yet,
the fix first moves the path argument into `ProjectPath`, so the attribute becomes the one place the
path is stated. A literal moves as written. A constant such as `AppHostProjects.Api.Path` moves as a
reference to that constant.

The override is never generated when a base class already implements `BuildResource`.

`ProjectPath` is a named argument on both `[ResourceDefinition]` and
`[ResourceDefinition<TResource>]`. It is a build-time declaration, not a bindable option.
`ResourcePath` is the general form and also covers JavaScript app resources; see
[JavaScript app paths](#javascript-app-paths-resourcepath).

### The declared path must be added (SG0018)

A hand-written `BuildResource` must call `AddDotnetProject` with the declared path. A generated one
always does, so SG0018 only applies when you write the override. The comparison normalises `\` and
`/`, so either separator is accepted. A computed (non-constant) path is accepted because it can't be
compared at compile time.

```csharp
// OK
builder.AddDotnetProject(Name, "../Example.Service/Example.Service.csproj");

// SG0018 (warning): the declared path is never added.
builder.AddDotnetProject(Name, "../Other.Service/Other.Service.csproj");
```

Without `ProjectPath`, ResourceKit still checks that `BuildResource` calls `AddDotnetProject` at all,
but it has no path to compare.

### `ProjectPath` is V2-only (SG0041)

`ProjectPath` is ignored by any resource that is not a `DotnetProjectResource`. SG0041 reports the
contradiction so a path that is never used cannot look validated. Use `ResourcePath` for an Aspire
JavaScript app; it reports SG0043 on any other resource.

### Both paths must agree (SG0042)

`ResourcePath` wins when both are set. If they declare different paths, SG0042 reports the conflict
so a stale `ProjectPath` cannot look like the validated value.

### Explicit base must use DotnetProjectResource (SG0019)

When a V2 project kit declares an explicit base class (non-generic attribute style), the base must
resolve to `DotnetProjectResource`. SG0019 is an execution-only warning.

```csharp
[ResourceDefinition("api", ProjectPath = "../Example.Service/Example.Service.csproj")]
partial class ApiResourceKit : ResourceKitBase<DotnetProjectResource>
{
    protected override IResourceBuilder<DotnetProjectResource> BuildResource(IDistributedApplicationBuilder builder)
        => builder.AddDotnetProject(Name, "../Example.Service/Example.Service.csproj");
}
```

## JavaScript app paths (`ResourcePath`)

`Aspire.Hosting.JavaScript` adds Vite, Next.js, Node, Bun and Deno apps by directory. `ResourcePath`
declares that directory on the kit and SG0018 validates the matching `Add*App` call, using the same
separator normalisation and computed-path allowance as `AddDotnetProject`:

```csharp
using Aspire.Hosting.JavaScript;

// Generates BuildResource as AddViteApp(builder, Name, "../../../web/packages/vite-app").
[ResourceDefinition<ViteAppResource>("web", ResourcePath = "../../../web/packages/vite-app")]
partial class WebResourceKit;

// AddNodeApp also needs a script path, so the override is written by hand and SG0018 validates it.
[ResourceDefinition<NodeAppResource>("worker", ResourcePath = "../../../web/packages/worker")]
partial class WorkerResourceKit
{
    protected override IResourceBuilder<NodeAppResource> BuildResource(IDistributedApplicationBuilder builder) =>
        builder.AddNodeApp(Name, "../../../web/packages/worker", "server.js");
}
```

- `BuildResource` is generated for `ViteAppResource` (`AddViteApp`) and `NextJsAppResource`
  (`AddNextJsApp`), leaving the run script at its `"dev"` default; set `RunScript` on the attribute to
  generate a different script. SG0044 reports an override that only repeats the generated call,
  including one that passes `"dev"` explicitly.
- Node, Bun and Deno apps are generated once `RunScript` is declared, for example
  `[ResourceDefinition<NodeAppResource>("worker", ResourcePath = "../worker", RunScript = "server.js")]`.
  Without `RunScript` they keep a hand-written override. A kit declared against the
  `JavaScriptAppResource` base type always needs a hand-written override. `RunScript` on any other
  resource type reports SG0047.

- Supported methods: `AddViteApp`, `AddNextJsApp`, `AddNodeApp`, `AddBunApp`, `AddDenoApp`,
  `AddJavaScriptApp`. The path is read from the `appDirectory` parameter (or `path` /
  `workingDirectory` when named).
- The resource type is recognised through `JavaScriptAppResource`, resolved by metadata name: a
  consumer that does not reference `Aspire.Hosting.JavaScript` is unaffected, and a `ResourcePath` on
  any other resource reports SG0043.

## Typed paths (`AppHostProjects`)

Declare each path once, in the AppHost project, and the package's build target emits a typed class.
`ResourceKitProject` declares a .NET project or app directory; `ResourceKitPath` declares any other
file or directory; `ResourceKitName` records a resource name with no path (a container, a hosted
service) so it can be referenced as a constant too:

```xml
<ItemGroup>
  <ResourceKitProject Include="..\..\dotnet-project" Name="api" />
  <ResourceKitProject Include="..\..\..\web\packages\vite-app" Name="web" />
  <ResourceKitPath Include="..\..\deploy\Dockerfile" Name="dockerfile" Kind="File" />
  <ResourceKitPath Include="..\..\certs" Name="certs" Kind="Directory" Optional="true" />
  <ResourceKitName Include="postgres" />
</ItemGroup>
```

```csharp
// Generated into the AppHost's root namespace.
internal static class AppHostProjects
{
    internal static class Api
    {
        public const string Name = "api";
        public const string Path = "../../dotnet-project";
    }

    internal static class Web
    {
        public const string Name = "web";
        public const string Path = "../../../web/packages/vite-app";
    }

    internal static class Postgres
    {
        public const string Name = "postgres";
    }
}
```

```csharp
// Both registrations are generated from the declared path.
[ResourceDefinition<DotnetProjectResource>(AppHostProjects.Api.Name, ProjectPath = AppHostProjects.Api.Path)]
partial class ApiResourceKit;

[ResourceDefinition<ViteAppResource>(AppHostProjects.Web.Name, ResourcePath = AppHostProjects.Web.Path)]
partial class WebResourceKit;
```

The path is declared once, in the csproj, and referenced once, on the attribute. `Path` is a `const`, so
the generator reads its value for the generated `BuildResource`. When you write the override yourself,
SG0018 validates the constant just as it validates a literal.

- The item's `Name` is the logical Aspire resource name for a path item and defaults to the leaf
  file/directory name. Only letters, digits, `.`, `_` and `-` are allowed (`RKP0003`).
- `ResourceKitName` takes its resource name from `Include` (`<ResourceKitName Include="postgres" />`)
  and emits only `Name`, never `Path`. It has no leaf to derive from, no existence check and no
  `Kind`/`Optional` metadata.
- `ClassName` overrides the generated nested type name, which otherwise defaults to PascalCase of `Name`
  (`dotnet-project` → `DotnetProject`). It must be a valid C# identifier (`RKP0002`), and two items
  may not resolve to the same one (`RKP0004`). `ResourceKitName` items take part in both checks.
- `Kind="File"` or `Kind="Directory"` asserts the path resolves to that kind (`RKP0005`); any other
  value is `RKP0006`.
- A relative path is emitted exactly as declared, with `/` separators, because Aspire resolves it from
  the AppHost project directory. It is not made absolute: generated source must not depend on the
  machine.
- A declared path that does not exist fails the build (`RKP0001`). Set `Optional="true"` on the item
  for a submodule or generated folder that may be absent, or
  `ResourceKitAppHostProjectsValidatePaths=false` to skip every check.
- The class defaults to `internal` in the AppHost's root namespace. Set
  `ResourceKitAppHostProjectsNamespace` to change the namespace (for example `Projects`),
  `ResourceKitAppHostProjectsClassName` to rename the class, and
  `ResourceKitAppHostProjectsVisibility` to make it `public`.

> [!NOTE]
> `AppHostProjects` is emitted by an MSBuild target in `buildTransitive`, not by the Roslyn generator.
> A source generator cannot see `ResourceKitProject`/`ResourceKitPath`/`ResourceKitName` items, and its own output is not
> visible to the analyzer that reports SG0018. Generating the constants before `CoreCompile` keeps them
> ordinary compilation input. Do not use assembly attributes as the declaration surface: MSBuild cannot
> validate them, a generator cannot check the filesystem deterministically, and a generator's output is
> not a compile-time constant for another attribute. Project-reference consumers inside a repository
> that does not use the NuGet package must import
> `Sdk/buildTransitive/Purview.Aspire.ResourceKit.targets` explicitly.
>
> This is a **C# AppHost** feature. F# and VB MSBuild AppHosts report `RKP0007`. TypeScript
> (`apphost.mts`) and Go (`apphost.go`) AppHosts have no MSBuild project; their SDK modules are generated
> by `aspire restore` from `aspire.config.json`, so typed paths there would belong in that generation
> pipeline rather than this package. A non-C# MSBuild project gets `RKP0007` rather than a `.cs` file it
> cannot compile.

## Generic vs non-generic styles

- **Generic style** (`[ResourceDefinition<TResource>(...)]`) is recommended for project resources:
  the type is declared on the attribute and the base is supplied by the generator.
- **Non-generic style** (`[ResourceDefinition(...)]` + explicit base) requires the base to use the
  declared project resource type (SG0019).

See [Attributes Reference](../reference/Attributes-Reference.md) for the base-type rules shared by all resources,
and [Diagnostics](../reference/Diagnostics.md) for the `RKP` build errors reported by `ResourceKitProject`, `ResourceKitPath`
and `ResourceKitName` items.

## See also

- [Attributes Reference](../reference/Attributes-Reference.md)
- [Diagnostics](../reference/Diagnostics.md)
