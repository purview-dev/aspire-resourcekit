# Configuration and options

`Purview.Aspire.ResourceKit` can generate host and resource options types so you can control names and
enablement without changing code.

## Generated options shape

A host options type contains one nested options object per resource.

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

...
```

The generated host options type exposes a `SectionName` constant that is used to bind configuration:

```csharp
public const string SectionName = "ShopHostKit";
```

### Child resource kits

When a kit declares `Parent = typeof(TParentKit)`, only roots are top-level host options. Children nest under
the parent's options, so the configuration path mirrors the ownership hierarchy:

```json
{
  "ShopHostKit": {
    "Postgres": {
      "IsEnabled": true,
      "Database": {
        "IsEnabled": true,
        "Name": "db"
      }
    }
  }
}
```

```csharp
public sealed partial class PostgresKitOptions
{
    public bool IsEnabled { get; set; } = true;

    public PostgresDatabaseKit.PostgresDatabaseKitOptions Database { get; init; } = new();
}
```

`OptionsHelper` resolves the nested path (`ShopHostKit:Postgres:Database:IsEnabled`). Existing root paths are
unchanged. See [Parent and child resource kits](concepts/Hierarchies.md).

Generated options are emitted as nested `sealed partial` classes. You can extend both host and resource
option types with custom properties.

## Extend host and resource typed options

### Extend host options

```csharp
[HostKit]
partial class ShopHostKit
{
    public sealed partial class ShopHostKitOptions
    {
        public bool EnablePreviewResources { get; set; }
    }
}
```

### Extend resource options

```csharp
[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]
sealed partial class APIKit
{
    partial class APIKitOptions
    {
        public string PublishEnvironmentVariableName { get; set; } = "PUBLISH_MARKER";
    }
}
```

> Tip: keep custom option members `public` with `get; set;` so configuration binding can populate them.
> Data annotations such as `[Required]` are honored by the generated `ValidateOnStart()` registration.

### Use extended options at runtime

- Access host-level values through `HostKit.Options`.
- Access resource-level values through `Options` in each resource kit.

Example:

```csharp
protected override void ConfigureResource()
{
    if (HostKit.Options.EnablePreviewResources)
    {
        ResourceBuilder.WithEnvironment(Options.PublishEnvironmentVariableName, "true");
    }
}
```

## Common configuration keys

Typical keys (example):

- `ShopHostKit:API:Name`
- `ShopHostKit:API:IsEnabled`
- `ShopHostKit:API:Mode`
- `ShopHostKit:API:Urls:Health:IsEnabled` (a declared `[ResourceUrl("Health", ...)]`)
- `ShopHostKit:Postgres:Database:IsEnabled` (a child resource kit)
- `ShopHostKit:Mode`
- `ShopHostKit:Groups:Data:IsEnabled`, `:Mode`, `:ShowInDashboard` (a `[ResourceGroup]`)

Configuration is bound by the generated extension method:

- Host options bind to `ShopHostKitOptions.SectionName` (for example `ShopHostKit`) and
  `ValidateOnStart()` is called.
- Resource options are nested by generated resource property name.
- Group options are nested under `Groups`, by group property name. See [Groups and URLs](concepts/Groups-and-URLs.md).

## Disable a resource

Set `IsEnabled=false` for that resource's options section.

```json
{
  "ShopHostKit": {
    "Redis": {
      "IsEnabled": false
    }
  }
}
```

## Select a run mode

Resource kits (and their host kit) expose a `Mode` option that selects which AppHost execution they
participate in. It defaults to `All`, so nothing changes unless you opt in.

| Mode | Participates when |
| --- | --- |
| `All` (default) | always |
| `LocalDevelopment` | run mode and the `Development` environment |
| `Run` | run mode, any environment |
| `Publish` | publish mode (`aspire publish` / `azd`) |

The attribute sets the default, and configuration can override it:

```csharp
[ResourceDefinition<AzureKeyVaultResource>("kv", ResourceKitMode.Publish)]
sealed partial class KeyVaultKit;
```

```json
{
  "ShopHostKit": {
    "Mode": "All",
    "KeyVault": { "Mode": "Publish" },
    "DocsSite": { "Mode": "LocalDevelopment" }
  }
}
```

The host `Mode` gates every resource in the host kit; a resource `Mode` gates only that resource.

Host options also expose a nullable `ModeOverride`. When set, it replaces the configured mode of the
host, every kit it composes and every group for that evaluation. It is designed primarily for tests
that need to run a local-development-only or publish-only resource:

```csharp
_fixture.Options.ModeOverride = ResourceKitMode.Run;
// or --ShopHostKit:ModeOverride=Run
```

It only overrides the mode gate; `IsEnabled`, ancestor disablement and `IsResourceEnabled` keep their
meaning. See [Enablement](concepts/Enablement.md) for the evaluation order.

## `IsEnabled` vs `IsResourceEnabled(...)`

Use both together for flexible control:

- `IsEnabled`: static/configured toggle (usually generated options), and the only member consumers
  need to check.
- `IsResourceEnabled(builder)`: runtime decision hook.

At runtime, `Build` evaluates the configured `Mode` first, then calls `IsResourceEnabled(builder)` when
`IsEnabled` is already `true`. If either gate excludes the kit, ResourceKit skips both `BuildResource(...)`
and `ConfigureResource()` for that resource. A kit disabled via `IsEnabled=false` is never re-enabled by
the hook.

See [Enablement](concepts/Enablement.md) for details.

## OptionsHelper for tests and overrides

For tests and scenario toggles, `OptionsHelper` converts typed assignments into command-line arguments
or environment variables. It can also flatten a populated options object into ASP.NET Core binder-style
environment variables:

```csharp
var args = OptionsHelper.Assign<ShopHostKit.ShopHostKitOptions>(
    c => c.API.IsEnabled = false,
    c => c.API.Name = "api-test"
).Build();
```

If you already hold a populated options instance, `OptionsHelper.Arguments(options).Build()` flattens it
into arguments (and `OptionsHelper.Environment(options)` into environment variables).

See [OptionsHelper](reference/OptionsHelper.md) for the complete API, including `Arguments`, `PathFor`,
`SectionNameFor`, and the `SG0020` single-property-path rule.

For resource wiring, `IResourceBuilder.WithEnvironment(options)` now accepts a populated options object
and emits environment variables using the same binder-style key convention.

## Section-name resolution

Generated options types carry a `SectionName` constant (for example `"ShopHostKit"`). When you do not
pass a section name explicitly, `OptionsHelper` resolves it as follows:

1. `const string SectionName` on the options type
2. Type name trimmed by one suffix: `Options`, `Settings`, `Configuration`, `Config`
3. Original type name

You can look up the resolved section name with
[`OptionsHelper.SectionNameFor`](reference/OptionsHelper.md#sectionnamefor).

## Tip

Prefer resource-level toggles over conditional host code. It keeps the composition model declarative
and testable.
