---
name: purview-resourcekit-testing
description: >-
  Use when testing a Purview.Aspire.ResourceKit AppHost - the TUnit.Aspire fixture pattern,
  integration-testing a running AppHost, overriding generated options from a test with OptionsHelper, testing parent/child hierarchies and nested child options
  or raw args, unit-testing the manual kit pattern, and the treenode filter for running the tiers.
metadata:
  product: Purview.Aspire.ResourceKit
  repository: purview-dev/aspire-resourcekit
---

# Testing with ResourceKit

ResourceKit is test-friendly by construction: composition is split into focused classes, and the
generated options give a typed way to override names and enablement from a test without a second
AppHost.

## Test tiers

ResourceKit requires **.NET 10** (the floor; the package also ships a `net11.0` asset). This repository uses
[TUnit](https://thomhurst.github.io/TUnit/) with [TUnit.Aspire](https://www.nuget.org/packages/TUnit.Aspire/),
under `src/tests`:

| Project | Covers |
| --- | --- |
| `ResourceKit.UnitTests` | runtime behaviour of the kit base types, hierarchies, graph validation, run modes, real Aspire models and `OptionsHelper` |
| `ResourceKit.IntegrationTests` | starts the Aspire 17 example AppHosts (`Example.AppHost`, `Example.ManualAppHost`) and covers custom options and the generated hierarchy model |
| `Example.IntegrationTests` | starts the Aspire 17 example AppHosts and asserts against real resources and Project V2 |
| `SourceGeneration.UnitTests` / `SourceGeneration.IntegrationTests` | generator output, diagnostics, suppression, code fixes, caching |
| `Repository.UnitTests` | the repository itself: authored skills, the architecture policy and its `Purview.BuildSdk` opt-ins |

Reports land in `TestResults/`. The project **name** sets the tier (`*.UnitTests` → `Category=Unit`);
nothing is tagged per test.

## Integration-testing an AppHost

Declare a fixture for the AppHost under test; `TUnit.Aspire` wires its start/stop lifecycle around
the fixture:

```csharp
using TUnit.Aspire;

namespace Purview.Aspire.ResourceKit.Fixtures;

public sealed class ExampleAppHostFixture<TAppHost> : AspireFixture<TAppHost>
    where TAppHost : class;
```

```csharp
using Projects;

[ClassDataSource<ExampleAppHostFixture<Example_AppHost>>(Shared = SharedType.PerTestSession)]
public sealed class ExampleAppHostIntegrationTests(ExampleAppHostFixture<Example_AppHost> fixture)
{
    [Test]
    public async Task AppHost_WhenServicesStarted_APIIsHealthy(CancellationToken cancellationToken)
    {
        // Arrange
        // The fixture is a running AppHost, started once for the test session.

        // Act
        var client = fixture.CreateHttpClient("api");
        var response = await client.GetAsync(new Uri("/health", UriKind.Relative), cancellationToken);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }
}
```

`SharedType.PerTestSession` matters: starting an AppHost per test is slow enough to change how you
write the suite.

For a hierarchy, assert the parent and child Aspire resources directly instead of only the generated
property shape: build the real `DistributedApplication` model, check the child resource is created from
`Parent` (the parent kit is itself the `IResourceBuilder`), and check that a disabled parent removes the whole subtree. `ResourceKit.UnitTests`
does this for PostgreSQL, VNET/subnets, storage and Service Bus without provisioning infrastructure. The
child's options path is nested (`HostKit:Parent:Child:IsEnabled`).

## Overriding options from a test

The generated extension binds host options from configuration, so a fixture can pass command-line
arguments to toggle resources.

Raw strings work:

```csharp
public sealed class CustomOptionsExampleAppHostFixture : AspireFixture<Projects.Example_AppHost>
{
    public const string AzureStorageName = "custom-options-azure-storage-example";

    protected override string[] Args =>
    [
        "--ExampleHostKit:Redis:IsEnabled=false",
        $"--ExampleHostKit:AzureStorage:Name={AzureStorageName}",
    ];
}
```

But prefer `OptionsHelper.Assign<TOptions>(...)` — typed, and refactor-safe:

```csharp
protected override string[] Args =>
[
    .. base.Args,
    .. OptionsHelper.Assign<ExampleHostKit.ExampleHostKitOptions>(
        c => c.Redis.IsEnabled = false,
        c => c.AzureStorage.Name = "custom-options-azure-storage-example"
    ).Build(),
];
```

Each `Assign` action must set exactly one property path (`SG0020`). The
`purview-resourcekit-options` skill covers `Assign`, `AsEnvironmentVariables`, `Environment`,
`PathFor` and `SectionNameFor`.

The same route flips a resource's run mode, which is how a test exercises publish-only or
local-development-only kits without a second AppHost:

```csharp
.. OptionsHelper.Assign<ExampleHostKit.ExampleHostKitOptions>(
    c => c.KeyVault.Mode = ResourceKitMode.LocalDevelopment
).Build(),
```

Assert that the override actually took effect, rather than that the host started:

```csharp
[Test]
public async Task AppHost_WithCustomOptions_IsPassedToTheHostKit(CancellationToken cancellationToken)
{
    // Arrange
    // The fixture starts the AppHost with the options above as command-line arguments.

    // Act
    await fixture.ConnectionStringIsUnavailableAsync(Platform.ResourceKits.Redis, cancellationToken);

    // Assert
    await Assert
        .That(fixture.GetResourceSnapshot(CustomOptionsExampleAppHostFixture.AzureStorageName))
        .IsNotNull()
        .Because("The custom Azure Storage name should be passed to the host kit.");
}
```

If you already have a populated options object, hold it on the fixture and flatten it with
`OptionsHelper.Arguments(...)` (for `Args`) or `OptionsHelper.Environment(...)` (for environment
variables). Both support `Override(...)` and `Ignore(...)`:

```csharp
public sealed class ExampleAppHostFixture : AspireFixture<Projects.Example_AppHost>
{
    public ExampleHostKit.ExampleHostKitOptions Options { get; } = new();

    protected override string[] Args =>
    [
        .. base.Args,
        .. OptionsHelper.Arguments(Options).Build(),
    ];
}
```

Tests can then set `fixture.Options.Redis.IsEnabled = false` directly. To run a
local-development-only kit in a non-development test host, set the host-wide override:

```csharp
fixture.Options.ModeOverride = ResourceKitMode.Run;
```

`ModeOverride` replaces the mode only; `IsEnabled`, disabled ancestors and `IsResourceEnabled` still
apply. `OptionsHelper` is reflection-based and annotated `[RequiresUnreferencedCode]`; the generated
AppHost path itself is AOT/trim analyzer clean.

## Unit-testing the manual pattern

The manual host pattern composes `ResourceKitBase<THostKit, TResource>` without generation, which
makes the lifecycle directly unit-testable: instantiate a kit, call `Build(builder)` then
`Configure()`, and assert on `ResourceBuilder` and the option-driven behaviour. Use it when you want
to test lifecycle semantics without starting anything.

## Running them

The fast local loop — unit tests only; the integration tests need Docker/Testcontainers:

```bash
just test-unit
```

`test-unit` is `just test "/*/*/*/*[Category=Unit]"`; pass any other tree-node filter to `just test`.

Everything, locally, including the AppHost integration tests:

```bash
just test
```

CI runs **everything**, not the unit tier: PR validation and the release both run every test project in
this table. A change that only passes `just test-unit` is not a passing PR. The integration project's
AppHost fixtures start serially and each target-framework test app gets its own Aspire port range, so
several AppHosts cannot be handed the same target port; keep those guarantees if you add a fixture.

Filtering uses the TUnit **tree-node** filter (`--treenode-filter`), not `--filter`: this repository
runs on Microsoft.Testing.Platform, where `dotnet test --filter` reports "Zero tests ran".

## Related skills

`purview-resourcekit-options` for `OptionsHelper` and enablement, and
`purview-resourcekit-authoring` for the lifecycle these tests exercise.
