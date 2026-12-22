---
name: purview-resourcekit-diagnostics
description: >-
  Use when a Purview.Aspire.ResourceKit build reports an SG00xx or RKP00xx diagnostic - what triggered
  it, how to fix it, which rules cover parent/child hierarchies, group placement, redundant
  ResourceBuilder access and redundant BuildResource overrides, which rules block source generation and which are execution-only warnings,
  which MSBuild errors come from ResourceKitProject/ResourceKitPath/ResourceKitName items, and why CS8618 is suppressed
  on IResourceBuilder properties.
metadata:
  product: Purview.Aspire.ResourceKit
  repository: purview-dev/aspire-resourcekit
---

# ResourceKit diagnostics

`ResourceKitDiagnosticAnalyzer` evaluates the `SGxxxx` rules, and the source generator uses the same
shared rule set to decide what it can generate.

ResourceKit also ships `ResourceKitDiagnosticSuppressor`, which suppresses **`CS8618`** for
non-nullable `IResourceBuilder<T>` properties on resource kits. Those are populated at runtime during
the `BuildResource`/`ConfigureResource` lifecycle, so "must contain a non-null value when exiting the
constructor" does not apply — and `SG0017` is the rule that actually tells you a property is never
assigned.

## The catalogue

| ID | Severity | Meaning |
| --- | --- | --- |
| `SG0001` | Error | A participating class is not `partial`. |
| `SG0002` | Info | A host kit exists but no resources were defined. |
| `SG0003` | Warning | Resources exist but no host kit was defined. |
| `SG0004` | Error | More than one `[HostKit]` class. |
| `SG0005` | Error | Two resources map to the same generated property name. |
| `SG0006` | Error | A resource does not derive from the expected generated base. |
| `SG0007` | Error | The resource name could not be inferred and `Name` was not set. |
| `SG0008` | Error | An explicit `PropertyName` is not a valid C# identifier. |
| `SG0009` | Error | Missing `IServiceCollection` dependency. |
| `SG0010` | Error | Missing configuration binder dependency. |
| `SG0011` | Error | Missing options configuration extensions dependency. |
| `SG0012` | Error | A non-empty constructor on an attributed class. |
| `SG0013` | Error | `ResourceDefinition` and `ResourceDefinition<TResource>` mixed on one class. |
| `SG0014` | Error | Non-generic `ResourceDefinition` without an explicit compatible base. |
| `SG0015` | Error | Generic `ResourceDefinition<TResource>` with an explicit base. |
| `SG0016` | Error | No Aspire resource type could be inferred or found. |
| `SG0017` | Warning | An `IResourceBuilder<T>` property is never assigned in `BuildResource` or `ConfigureResource`. |
| `SG0018` | Warning | A project resource kit does not add the declared project path via `AddDotnetProject(...)`. |
| `SG0019` | Warning | A project resource kit's explicit base does not use `DotnetProjectResource`. |
| `SG0020` | Error | An `OptionsHelper.Assign` action sets more than one property path. |
| `SG0021` | Error | An `[InGroup<TGroup>]` type, or a group's `Parent`, is not a `[ResourceGroup]` class in this compilation. |
| `SG0022` | Error | A resource group is its own ancestor. |
| `SG0023` | Error | Two groups share a name (case-insensitive, as the dashboard compares names) or a property name. |
| `SG0024` | Warning | A kit marks more than one group `Primary`; the first is used. |
| `SG0025` | Error | A `[ResourceGroup]` class declares a base type. |
| `SG0026` | Error | Two URLs on one kit or group share a name. |
| `SG0027` | Error | An `[EndpointUrl]`, or a URL with an `Endpoint`, on a resource or group without endpoints. |
| `SG0028` | Warning | A relative URL on a resource or group without endpoints; it is skipped at runtime. |
| `SG0029` | Error | A group declares its parent more than once (`ResourceGroup<TParent>` and `Parent`, or both attributes). |
| `SG0030` | Error | A group is generic, or nested in a generic type. |
| `SG0031` | Error | A group is also a resource kit, or carries `[InGroup]`. |
| `SG0032` | Error | A resource kit declares itself as its parent. |
| `SG0033` | Error | The parent chain contains a cycle; the message prints the path. |
| `SG0034` | Error | The declared parent type is not a resource kit. |
| `SG0035` | Error | The declared parent is not part of this host kit composition. |
| `SG0036` | Error | The generated child property collides with a member on the parent. |
| `SG0037` | Error | Two children of one parent use the same generated property name. |
| `SG0038` | Error | The generated `Parent` member collides with a user-authored member. |
| `SG0039` | Warning | A child's explicit primary group differs from its parent's; visual placement follows the child's group. |
| `SG0040` | Info | A resource kit is already an `IResourceBuilder<TResource>`; `.ResourceBuilder` is redundant. |
| `SG0041` | Warning | `ProjectPath` is set on a resource that is not a `DotnetProjectResource`, so it is ignored. |
| `SG0042` | Warning | `ProjectPath` and `ResourcePath` declare different paths; `ResourcePath` is used, so one must be fixed or removed. |
| `SG0043` | Warning | `ResourcePath` is set on a resource that is not added by path, so it is ignored. |
| `SG0044` | Info | A `BuildResource` override only calls `AddDotnetProject`/`AddViteApp`/`AddNextJsApp` with `Name` and the path, which ResourceKit generates. The code fix removes it, first moving the path into `ProjectPath`/`ResourcePath` when the attribute has none. |
| `SG0045` | Error | A `[ResourceGroup]` class is nested in another type; it must be declared at namespace scope. |
| `SG0046` | Error | A `[ResourceGroup]` class and its host kit are declared with different accessibility. |
| `SG0047` | Warning | `RunScript` is set on a resource that is not an Aspire JavaScript app; the value is ignored. |

`SG0018` applies only to a hand-written `BuildResource`. A `DotnetProjectResource`, `ViteAppResource` or
`NextJsAppResource` kit that declares its path and writes no override gets the registration generated.

## Execution-only versus generation-blocking

`SG0017`, `SG0018`, `SG0019`, `SG0024`, `SG0028`, `SG0042`, `SG0043` and `SG0047` are **execution-only**. They report things that break the resource at
runtime — an unset builder property, a project that is never registered, a base that cannot build a
project — but they deliberately do **not** stop generation, and are warnings for that reason.

`SG0041` is a different kind of warning: the resource still builds and runs, but its `ProjectPath` is
ignored because the resource is not a `DotnetProjectResource`. `SG0042`/`SG0043` cover the same ground
for `ResourcePath` and are tracked as execution-only, so a half-finished kit still generates: `SG0042`
means `ResourcePath` is validated and the conflicting `ProjectPath` is stale, and `SG0043` means the
declared `ResourcePath` is ignored entirely.

The point is practical: a resource kit whose `BuildResource` does not yet register its declared
project is still generated, and the host kit still emitted, so you can finish the override instead of
losing the whole output to a half-written method.

Only the Error-severity rules block generation.

## Fast triage

1. Is every host/resource class `partial`?
2. Is there exactly one `[HostKit]` in the compilation?
3. Are the generated property names unique?
4. Does each resource use one attribute style, with a matching base?
5. Is `Name` set where inference cannot determine it?
6. Is every `[ResourceGroup]` class at namespace scope, with the same accessibility as the host kit?

## Common fixes

### `SG0005` — duplicate generated property names

```csharp
[ResourceDefinition<DotnetProjectResource>("api", PropertyName = "Api", ProjectPath = "../Api/Api.csproj")]
[ResourceDefinition<DotnetProjectResource>("admin", PropertyName = "AdminApi", ProjectPath = "../Admin/Admin.csproj")]
```

### `SG0008` — invalid `PropertyName`

Valid C# identifiers only: `Api`, `RedisCache`, `OrderDb`.

### `SG0004` — multiple host kits

One `[HostKit]` per compilation. Split scenarios into separate projects.

### `SG0013` / `SG0014` / `SG0015` — attribute style and base type

One style per class. Non-generic `[ResourceDefinition("name")]` needs an explicit compatible base;
generic `[ResourceDefinition<TResource>("name")]` must **not** declare one.

### `SG0017` — unassigned `IResourceBuilder<T>`

Every such property, nullable or not, must be assigned in `BuildResource` or `ConfigureResource`:

```csharp
[ResourceDefinition<AzureSqlServerResource>("sql")]
sealed partial class SqlServerKit
{
    public IResourceBuilder<AzureSqlDatabaseResource> Database { get; private set; }

    protected override void ConfigureResource()
    {
        Database = ResourceBuilder.AddDatabase("changeops-db", "ChangeOps");
        base.ConfigureResource();
    }
}
```

### `SG0021`–`SG0031`, `SG0045`–`SG0046` — groups and URLs

- `SG0021`: the type in `[InGroup<T>]`, or in `Parent = typeof(T)`, must be a `[ResourceGroup]` class declared
  in the same project.
- `SG0022` / `SG0031`: a group can never contain itself. Nest groups through one parent, as
  `[ResourceGroup<TParent>]` or `Parent = typeof(TParent)` (not both: `SG0029`), and keep kits and groups as
  separate classes.
- `SG0025`: remove the base type from the group class; the generator supplies `ResourceKitGroup<THostKit>`.
- `SG0026`: give each `[ResourceUrl]` a unique name. `[EndpointUrl]` takes its name from the endpoint, so two
  `[EndpointUrl("https")]` also collide.
- `SG0027` / `SG0028`: a group, or a kit for a resource without endpoints such as a `ParameterResource`, can
  only show an **absolute** URL.
- `SG0045` / `SG0046`: the group class is a second partial declaration of a class the generator completes,
  emitted beside the host kit. Declare it at **namespace scope** (a nested group loses its containing types
  and its `*Options` path stops resolving — CS0426) and with the **same accessibility as the host kit**: a
  `public` group under an `internal` host kit derives from a less accessible base (CS9338/CS0051), and an
  `internal` group under a `public` host kit is exposed by the host kit's public `Groups` accessor (CS0053).
  Both are errors, and both block generation, so no generated code is emitted to fail in their place.

### `SG0032`–`SG0038` — parent/child hierarchies

- `SG0032` / `SG0033`: a kit can never be its own parent or form a parent chain that loops. Move the
  intended root up the chain. The cycle diagnostic prints the path, for example
  `PostgresKit -> DatabaseKit -> MigrationKit -> PostgresKit`.
- `SG0034` / `SG0035`: `Parent = typeof(T)` must name a `[ResourceDefinition]` kit in the same compilation
  and host composition.
- `SG0036` / `SG0038`: the generated child property or `Parent` accessor collides with a member you already
  declared. Rename the member or set a different `PropertyName`.
- `SG0037`: child property names must be unique **within one parent**. Two different parents can both have a
  `Database` child.

Manual graphs are validated at runtime before any Aspire resource is created; a self-parent, cycle, missing
parent or foreign-host parent throws `InvalidOperationException` even when the generator was not involved.

`SG0039` is the group/hierarchy warning: a child with no `[InGroup]` inherits its parent's primary group, but
an explicit child group overrides that. ResourceKit parentage does not add an Aspire visual parent, so the
child then renders in its own group; if an Aspire parent relationship exists, it renders under the parent and
the child's group is not where it appears. Use the same primary group or accept the placement deliberately.

`SG0040` reports `Parent.ResourceBuilder.AddDatabase(...)` because a kit is already an `IResourceBuilder`.
Use `Parent.AddDatabase(...)`. The "Use the resource kit directly" code fix removes the hop. It only offers
the fix when the kit is the receiver of the next call, not when the builder is passed as an argument and the
expected parameter type could differ.

### `SG0041`-`SG0044`, `SG0047` - declared paths and JavaScript scripts

- `SG0041`: `ProjectPath` only means something on a `DotnetProjectResource`. Use `ResourcePath` for a
  JavaScript app, or remove it.
- `SG0042`: `ProjectPath` and `ResourcePath` disagree and `ResourcePath` is used. Keep one.
- `SG0043`: the resource type is not added by path, so `ResourcePath` is ignored. Remove it.
- `SG0047`: `RunScript` only means something on an Aspire JavaScript app resource (`AddViteApp`,
  `AddNextJsApp`, `AddNodeApp`, `AddBunApp`, `AddDenoApp`, `AddJavaScriptApp`). Remove it from other
  resource types.
- `SG0044`: the override only calls `AddDotnetProject`, `AddViteApp` or `AddNextJsApp` with `Name` and
  the path, which ResourceKit generates when the kit writes no `BuildResource`:

```csharp
// SG0044
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
partial class ApiResourceKit
{
    protected override IResourceBuilder<DotnetProjectResource> BuildResource(IDistributedApplicationBuilder builder)
        => builder.AddDotnetProject(Name, "../Api/Api.csproj");
}

// Correct
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
partial class ApiResourceKit;
```

The **"Remove the redundant BuildResource override"** code fix does that. When the attribute declares no
path, the fix is **"Declare the path as `ProjectPath` (or `ResourcePath`) and remove BuildResource"**,
and a constant such as `AppHostProjects.Api.Path` moves as a reference, not as its value. An override
that passes anything else, such as a non-default Vite script or a fluent call, is not reported.

### `SG0020` — one property path per `Assign` action

```csharp
// SG0020
OptionsHelper.Assign<ShopHostKitOptions>(o =>
{
    o.API.IsEnabled = false;
    o.API.Name = "api-test";
});

// Correct
OptionsHelper.Assign<ShopHostKitOptions>(
    o => o.API.IsEnabled = false,
    o => o.API.Name = "api-test"
);
```

Visual Studio offers a **"Split into separate assignments"** code fix.

## MSBuild project path errors (`RKP`)

`ResourceKitProject`, `ResourceKitPath` and `ResourceKitName` items are validated by the build before
compilation, so these are MSBuild errors, not `SG` analyzer diagnostics:

| ID | What it means |
| - | - |
| `RKP0001` | The declared path does not exist relative to the AppHost project directory. Fix the relative depth, or set `Optional="true"` when it may be absent. |
| `RKP0002` | The derived or explicit `ClassName` is not a valid C# identifier. |
| `RKP0003` | The resource `Name` contains a character Aspire or the generated literal cannot represent. |
| `RKP0004` | Two items generate the same nested class name under `AppHostProjects`; set `ClassName` on one. |
| `RKP0005` | `Kind="File"` resolves to a directory, or `Kind="Directory"` resolves to a file. |
| `RKP0006` | `Kind` is set to something other than `File` or `Directory`. |
| `RKP0007` | The project is not a C# AppHost; the generated class is C# source. |

Use `ResourceKitProject` for a .NET project or app directory, `ResourceKitPath` for any other file or
directory, and `ResourceKitName` for a resource with no path (a container, a hosted service). The
generated `AppHostProjects` constants keep their `const`-ness, so the generator can read one from
`ProjectPath`/`ResourcePath`, and `SG0018` can compare it with a hand-written override.

## Related skills

`purview-resourcekit-authoring` for the attribute and lifecycle rules behind most of these, and
`purview-resourcekit-options` for `SG0020` and `OptionsHelper`.
