---
name: purview-resourcekit-options
description: >-
  Use when configuring Purview.Aspire.ResourceKit through options - the generated host and resource
  options shape including nested child-kit options, extending them with custom properties, selecting a run mode with Mode, inherited enablement, section-name
  resolution, disabling a resource with IsEnabled, disabling a resource group, overriding a declared
  dashboard URL, overriding enablement with IsResourceEnabled, and building args or environment
  variables with OptionsHelper.
metadata:
  product: Purview.Aspire.ResourceKit
  repository: purview-dev/aspire-resourcekit
---

# Configuration, enablement and OptionsHelper

ResourceKit generates typed options for the host and for each resource, so names, enablement and the
run mode are configuration rather than code.

## The generated shape

```csharp
public class ShopHostKitOptions
{
    public const string SectionName = "ShopHostKit";

    public ResourceKitMode Mode { get; set; } = ResourceKitMode.All;

    public APIKitOptions Api { get; set; } = new();
    public RedisKitOptions Redis { get; set; } = new();
}

public class APIKitOptions
{
    public string Name { get; set; } = "api";
    public bool IsEnabled { get; set; } = true;
    public ResourceKitMode Mode { get; set; } = ResourceKitMode.All;
}
```

Host options bind to `SectionName` and `ValidateOnStart()` is called; resource options nest under the
generated resource property name. Typical keys: `ShopHostKit:API:Name`, `ShopHostKit:API:IsEnabled`,
`ShopHostKit:API:Mode`, `ShopHostKit:Mode`.

### Child kits

Only roots are host-level options. A kit declared with `Parent = typeof(TParentKit)` nests its options
under the parent, so the configuration path mirrors the ownership hierarchy:

```csharp
public sealed partial class PostgresKitOptions
{
    public bool IsEnabled { get; set; } = true;
    public PostgresDatabaseKit.PostgresDatabaseKitOptions Database { get; init; } = new();
}
```

```json
{ "ShopHostKit": { "Postgres": { "Database": { "IsEnabled": false } } } }
```

`OptionsHelper.Assign<ShopHostKitOptions>(o => o.Postgres.Database.IsEnabled = false)` produces
`--ShopHostKit:Postgres:Database:IsEnabled=false`. A nested child can be disabled independently, but never
re-enabled while an ancestor is disabled. See `purview-resourcekit-authoring` for the hierarchy rules.

```csharp
var args = OptionsHelper.Assign<ShopHostKit.ShopHostKitOptions>(
    c => c.Postgres.Database.IsEnabled = false
).Build();
```

Two further option families appear when they are declared:

- **Resource groups.** `[ResourceGroup]` adds `ShopHostKit:Groups:<Group>:{IsEnabled|Mode|ShowInDashboard}`.
  A kit builds only when its own gates pass **and** every group it belongs to, and every ancestor of
  those groups, is enabled for the run. The host kit checks this before `IsResourceEnabled`, in the same
  step as the host `Mode`, so `IsEnabled` and `IsResourceEnabled` keep their meaning.
- **Named URLs.** `[ResourceUrl("Health", ...)]` and `[EndpointUrl("https")]` add
  `ShopHostKit:API:Urls:<Name>:{Url|DisplayText|Endpoint|DisplayLocation|IsEnabled}`. Each one is a
  `ResourceKitUrl`. An endpoint URL is named after its endpoint in PascalCase (`otlp-grpc` → `OtlpGrpc`).

```text
--ShopHostKit:Groups:Data:IsEnabled=false   # every kit in Data and its child groups
--ShopHostKit:API:Urls:Health:IsEnabled=false
```
## Extending them

Generated options are nested `sealed partial` classes, so you add your own properties on the host kit
or the resource kit:

```csharp
[HostKit]
partial class ShopHostKit
{
    public sealed partial class ShopHostKitOptions
    {
        public bool EnablePreviewResources { get; set; }
    }
}

[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
sealed partial class APIKit
{
    partial class APIKitOptions
    {
        public string PublishEnvironmentVariableName { get; set; } = "PUBLISH_MARKER";
    }
}
```

Keep custom members `public` with `get; set;` so configuration binding can populate them. Data
annotations such as `[Required]` are honoured by the generated `ValidateOnStart()` registration.

At runtime, host values come from `HostKit.Options` and resource values from `Options`:

```csharp
protected override void ConfigureResource()
{
    if (HostKit.Options.EnablePreviewResources)
        ResourceBuilder.WithEnvironment(Options.PublishEnvironmentVariableName, "true");
}
```

## Section-name resolution

When a section name is not passed explicitly, it resolves in this order:

1. `const string SectionName` on the options type;
2. the type name trimmed by **one** suffix — `Options`, `Settings`, `Configuration`, `Config`;
3. the original type name.

Suffix trimming ignores generic type arguments. `OptionsHelper.SectionNameFor<T>()` (or the `Type`
overload) returns the resolved name.

## Run modes

`Mode` selects which AppHost execution a kit participates in, so publish-only and local-only resources
are configuration instead of branching code:

| Mode | Participates when |
| --- | --- |
| `All` (default) | always |
| `LocalDevelopment` | run mode and the `Development` environment |
| `Run` | run mode, any environment |
| `Publish` | publish mode (`aspire publish` / `azd`) |

Declare the default on the attribute (named property or constructor argument):

```csharp
[ResourceDefinition<AzureKeyVaultResource>("kv", ResourceKitMode.Publish)]
[ResourceDefinition<ParameterResource>(Mode = ResourceKitMode.Publish)]
```

Override it from configuration, host-wide or per resource:

```json
{ "ShopHostKit": { "Mode": "All", "KeyVault": { "Mode": "Publish" } } }
```

The host `Mode` gates every resource in the host kit; a resource `Mode` gates that resource only. Manual
kits override the `Mode` property instead. `ResourceKitModeExtensions.IsEnabledFor(mode, builder)`
evaluates a mode yourself if you need to.

Host options also have a nullable `ModeOverride`. When non-null, it replaces the mode used to evaluate
the host, every kit (including children) and every group — useful in tests to run a
local-development-only or publish-only kit without overriding each `Mode`:

```csharp
_fixture.Options.ModeOverride = ResourceKitMode.Run; // or --ShopHostKit:ModeOverride=Run
```

It does not change `IsEnabled` or `IsResourceEnabled`; those gates still apply.

## `IsEnabled` versus `IsResourceEnabled`

Two toggles, and the interaction is the part people get wrong:

- **`IsEnabled`** — the persisted/configured flag, usually bound from generated options, and the only
  member consumers need to check.
- **`IsResourceEnabled(builder)`** — the runtime decision hook. Its default returns `IsEnabled`.

During `Build`:

1. the configured `Mode` is evaluated first; if it does not participate, `IsEnabled` becomes `false` and
   the hook never runs;
2. if `IsEnabled` is `true`, `IsResourceEnabled(builder)` is called and its result assigned back to
   `IsEnabled`;
3. if the result is `false`, both `BuildResource(...)` and `ConfigureResource()` are skipped.

Two consequences worth stating plainly:

- **The hook only runs when `IsEnabled` is already `true` and the mode participates.** A kit disabled
  through options is *never* re-enabled by the hook. That is deliberate: configuration is the outer gate.
- **`ResourceBuilder` cannot be accessed while the resource is disabled** — the property guards
  itself and throws `InvalidOperationException`.

A child adds the ancestor gate. If any ancestor is disabled, the child is effectively disabled even when
its own `IsEnabled` is `true`, and its hook is not invoked. `IsEnabled` is the configured value before
`Build` and the effective value afterwards; `ConfiguredIsEnabled` and `EffectiveIsEnabled` expose both
explicitly.

Override the hook when enablement depends on runtime state that is not a mode:

```csharp
// A feature flag, not an execution mode.
protected override bool IsResourceEnabled(IDistributedApplicationBuilder builder) =>
    builder.Configuration["Features:KeyVault"] == "true";
```

Publish-only resources need no hook — use the mode:

```csharp
[ResourceDefinition<AzureKeyVaultResource>("kv", ResourceKitMode.Publish)]
sealed partial class KeyVaultKit;
```

Disabling from configuration needs no code change:

```json
{ "ShopHostKit": { "Redis": { "IsEnabled": false } } }
```

## `OptionsHelper`

Builds configuration arguments or environment variables from strongly typed assignment expressions,
or by flattening a populated options object. Built for integration-test fixtures, scenario toggles
and CLI overrides.

### `Assign`

```csharp
var args = OptionsHelper.Assign<ShopHostKit.ShopHostKitOptions>(
    c => c.API.IsEnabled = false,
    c => c.API.Name = "api-test"
).Build();
// --ShopHostKit:API:IsEnabled=false
// --ShopHostKit:API:Name=api-test
```

**Each action must set exactly one property path.** A block-bodied lambda setting several is
`SG0020`, with a "Split into separate assignments" code fix in Visual Studio:

```csharp
// SG0020
OptionsHelper.Assign<ShopHostKitOptions>(o =>
{
    o.API.IsEnabled = false;
    o.API.Name = "api-test";
});
```

An explicit root section name is accepted too:
`OptionsHelper.Assign<…>("MySection", c => c.API.IsEnabled = false)`.

### `AsEnvironmentVariables`

```csharp
var envVars = OptionsHelper.Assign<ShopHostKit.ShopHostKitOptions>(
    c => c.API.IsEnabled = false
).AsEnvironmentVariables().Build();
// { "ShopHostKit__API__IsEnabled": "false" }
```

### `Environment` — flatten a populated object

```csharp
var envVars = OptionsHelper.Environment(new ShopOptions
{
    Api = new ApiOptions { Name = "api-test", Enabled = true },
    ReplicaNames = ["a", "b"],
    Labels = { ["region"] = "west" },
})
.Override(static o => o.Api.Name = "api-prod")
.Ignore(static o => o.Labels)
.Build();
```

Binder-style keys: `Shop__Api__Name`, `Shop__Api__Enabled`, `Shop__ReplicaNames__0`,
`Shop__ReplicaNames__1`, `Shop__Labels__region`. `Override(...)` replaces values before emission;
`Ignore(...)` drops properties.

The dictionary goes straight to a resource — keys are preserved verbatim, which matters for things
like `Services__ServiceName`:

```csharp
ResourceBuilder.WithEnvironment(OptionsHelper.Environment(Options).Build());
```

### `Arguments` — flatten a populated object

The command-line counterpart to `Environment`: flatten a populated options object into args, with
`Override(...)` and `Ignore(...)`:

```csharp
var args = OptionsHelper
    .Arguments(new ShopOptions { Api = new ApiOptions { Name = "api-test" } })
    .Override(static o => o.Api.Name = "api-prod")
    .Ignore(static o => o.Api.Enabled)
    .Build();
// --Shop:Api:Name=api-prod
```

Arguments are sorted by path; `null` values and computed get-only leaves are skipped. A test fixture
can expose one options instance and avoid duplicating its properties:

```csharp
public sealed class ShopAppHostFixture : AspireFixture<Projects.AppHost>
{
    public ShopHostKit.ShopHostKitOptions Options { get; } = new();

    protected override string[] Args =>
    [
        .. base.Args,
        .. OptionsHelper.Arguments(Options).Build(),
    ];
}
```

`OptionsHelper` is reflection-based and its entry points carry `[RequiresUnreferencedCode]`; the
generated extension uses generated reflection-free binding instead.

### `PathFor`

```csharp
var path = OptionsHelper.PathFor<ShopHostKit.ShopHostKitOptions>(f => f.API.Name);   // "API.Name"
```

### With TUnit.Aspire

```csharp
protected override string[] Args =>
[
    .. base.Args,
    .. OptionsHelper.Assign<ShopHostKit.ShopHostKitOptions>(
        c => c.API.IsEnabled = false,
        c => c.API.Name = "api-test"
    ).Build(),
];
```

## A preference worth keeping

Prefer a resource-level toggle to conditional host code. It keeps the composition declarative, and it
is the difference between a test that flips a config key and one that needs a different AppHost.

## Related skills

`purview-resourcekit-authoring` for the composition model, `purview-resourcekit-testing` for test
hosts, `purview-resourcekit-diagnostics` for `SG0020` and the rest.
