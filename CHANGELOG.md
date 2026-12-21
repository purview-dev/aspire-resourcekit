# Changelog

All notable changes to `Purview.Aspire.ResourceKit` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [3.0.0] - 2026-12-21

### Added

- **Name-only `ResourceKitName` items.** A `<ResourceKitName Include="postgres" />` records an Aspire
  resource name that has no project or app path and generates `AppHostProjects.Postgres.Name` with no
  `Path` constant. It shares the resource-name (`RKP0003`), class-name (`RKP0002`) and duplicate-class
  (`RKP0004`) validation with `ResourceKitProject`/`ResourceKitPath`, and generates `AppHostProjects`
  even when the project declares no path items.
- **Generated `BuildResource` for path-based kits.** A `DotnetProjectResource`, `ViteAppResource` or
  `NextJsAppResource` kit that declares `ProjectPath`/`ResourcePath` and writes no `BuildResource` gets
  the `AddDotnetProject`/`AddViteApp`/`AddNextJsApp` registration generated from the declared path. It
  is not generated when the kit writes the override or an explicit base class implements it.
- **SG0045** (Error) reports a `[ResourceGroup]` class nested inside another type, and **SG0046** (Error)
  reports a group declared with a different accessibility than its host kit. Both block generation, so the
  failure is one diagnostic on the declaration instead of a wall of errors in generated code: a nested group
  lost its containing types (`CS0426`) while still referencing its `*Options` through them, a `public` group
  under an `internal` host kit derived from a less accessible base (`CS9338`/`CS0051`), and the inverse
  pairing exposed an `internal` group from the host kit's public `Groups` accessor (`CS0053`).
- **SG0044** (Info) reports a `BuildResource` override that only repeats the generated call; its code
  fix removes the override, first moving the path into `ProjectPath`/`ResourcePath` when the attribute
  does not declare it.

### Changed

- **Breaking: Aspire 13 support removed; Aspire 17 is now the minimum.** The package declares
  `Aspire.Hosting` 17 (`AspireVersion` at 17.0.2) as its floor, and `Aspire17Version` is folded into
  `AspireVersion`. The Aspire 13.6 `Example.Pre17.*` examples and their integration coverage are
  removed, and `Example.AppHost17` / `Example.ManualAppHost17` are renamed to `Example.AppHost` /
  `Example.ManualAppHost` (`Example17.IntegrationTests` becomes `Example.IntegrationTests`). Upgrade the
  AppHost to Aspire 17 before taking 3.0; see
  [Upgrading to 3.0](docs/wiki/project/Release-Notes.md#upgrading-to-30).
- **Breaking: legacy Aspire 13 project resource form removed.** `[ResourceDefinition<Projects.X>]` and
  `IProjectMetadata` type arguments are no longer mapped to `ProjectResource` and `AddProject<T>`; they
  report `SG0016`. Convert each project kit to
  `[ResourceDefinition<DotnetProjectResource>(..., ProjectPath = "...")]` (or an explicit
  `ResourceKitBase<..., DotnetProjectResource>` base) and `AddDotnetProject`. SG0018 now checks
  `AddDotnetProject`, and SG0019 names `DotnetProjectResource` as the required explicit base. See
  [Migrating from Aspire 13](docs/wiki/concepts/Project-Resources.md#migrating-from-aspire-13).

### Fixed

- **`OptionsHelper.Assign` ignores computed properties.** It infers the path an assignment set by
  comparing two seeded copies of the options, and counted every get-only leaf as set because it can
  never be seeded. A kit with `[EndpointUrl]` or `[ResourceUrl]` carries a `ResourceKitUrl`, whose
  `IsAbsolute` is computed, so every `Assign<THostKitOptions>(o => ...)` on that host kit threw "Found
  n candidate paths". Get-only leaves are now skipped: they can be neither assigned nor configured.
- **`[EndpointUrl]` no longer reveals Aspire's hidden `localhost` URL.** With a dev domain, Aspire shows
  the dev-domain URL and keeps a details-only `localhost` copy of the same endpoint. `ResourceKitUrl.Apply`
  set the display text and `SummaryAndDetails` on both, so the dashboard showed two links with the same
  name, one of them on `localhost`. It now customises only the URLs Aspire shows (all of them when it
  shows none), and a relative `[ResourceUrl]` resolves against the shown URL before the hidden copy.
- **Aspire 17 migration guidance no longer loses `Projects.*` projects.** `Aspire.AppHost.Sdk` marked
  every `<ProjectReference>` `IsAspireProjectResource=true`; `Microsoft.NET.Sdk` does not, so a plain
  reference stops generating its `Projects.*` type and the project's path is lost. The migration skill
  and the project-resources page now inventory every reference before the SDK changes, and convert each
  one to a `<ResourceKitProject>` or keep it with the metadata restored.

## [2.1.0] - 2026-11-18

### Added

- **Aspire 17 Project V2 support.** Declare
  `[ResourceDefinition<DotnetProjectResource>("api", ProjectPath = "../Api/Api.csproj")]` and build with
  `AddDotnetProject`. The generator emits `ResourceKitBase<THostKit, DotnetProjectResource>`; SG0018
  validates that `BuildResource` adds the same project path (normalising `\`/`/`), and SG0019 checks that
  an explicit base resolves to the declared project resource type. The new `ProjectPath` named argument is
  reported by SG0041 when it is used with a resource that is not `DotnetProjectResource`.
- **Aspire 13.6 remains supported.** The published package still declares the `Aspire.Hosting` 13.6.5
  floor and resolves `DotnetProjectResource` by metadata name only, so a 13.6 consumer that never
  references `Aspire.Hosting.Dotnet` is unaffected. `verify-consumers` now builds both a 13.6 and a 17
  consumer from the packed package.

### Changed

- **Two example families.** `Example.Pre17.AppHost` / `Example.Pre17.ManualAppHost` keep the Aspire
  13.6 `Aspire.AppHost.Sdk` form and stay buildable without the Aspire CLI.
  `Example.AppHost` / `Example.ManualAppHost` use `Microsoft.NET.Sdk`, `AddDotnetProject` and
  Project V2; both pipelines install the pinned Aspire CLI from `.config/aspire-version` before building
  them. `Example.IntegrationTests` covers the 17 pair on net10.0.
- SG0018 and SG0019 messages name both project APIs (`AddProject<T>` / `AddDotnetProject`) and the
  declared project resource type. Diagnostic text is not part of the public contract.
- **Documentation organised into topic folders.** `docs/wiki` gained `concepts/`, `reference/`,
  `testing/` and `project/`, plus a `_Sidebar.md` that declares the published reading order.
  `Getting-Started.md` stays at the root as `docs.rootPage`, and `Examples.md` /
  `Configuration-and-Options.md` stay there because `useCases[].docsPage` addresses them as single URL
  segments. Every moved page's previous URL is listed in `docs/wiki/_redirects.yml`.

## [2.0.0] - 2026-11-16

### Added

- **Run modes** — `ResourceKitMode` (`All`, `LocalDevelopment`, `Run`, `Publish`) selects which AppHost
  execution a host kit or resource kit participates in. Declare the default on `[HostKit]` /
  `[ResourceDefinition]` (named property or constructor argument), override it from configuration
  (`<HostKit>:Mode`, `<HostKit>:<Resource>:Mode`), and `Build` gates on it before `IsEnabled` and
  `IsResourceEnabled(builder)`, so publish-only and local-development-only resources need no code.
- **.NET 11 runtime leg** — the package now ships `lib/net11.0` alongside `lib/net10.0`. A .NET 11
  AppHost resolves the net11.0 asset; .NET 10 consumers keep the floor. `verify-consumers` builds a
  multi-targeted consumer and asserts both assets and the generated output on both frameworks.
- **`OptionsHelper.PathFor<TOptions, TValue>`** — a non-boxing selector overload. The existing
  `object?`-returning overload forces a boxing conversion into the expression tree for value-type
  members; the generic overload keeps the member in its natural type. `Ignore` now resolves selectors
  to paths once, at call time, rather than re-walking the expression at `Build()`.
- **Package validation** — `pack` compares the package with the published `1.1.0` baseline and fails
  on a removed or changed public API, the way a test fails on a behaviour change.
- **Resource groups.** `[ResourceGroup]` marks a partial class as a named group, which can nest under
  another (`[ResourceGroup<TParent>]` or `Parent = typeof(TParent)`), and `[InGroup<TGroup>]` adds a resource kit to one or more groups.
  A group's `IsEnabled` and `Mode` (`<HostKit>:Groups:<Group>`) gate every kit in it and in its child
  groups. In run mode each group is a `ResourceKitGroupResource` dashboard node that the kit's primary
  group parents it to, and the node is excluded from the manifest. The host kit gains a typed `Groups`
  accessor. Manual host kits use `ResourceKitGroup<THostKit>` and `AddResource(kit, groups)`. A resource that is not a kit,
  such as DbGate beside SQL Server, joins a group's node with `builder.WithResourceGroup(group)`.
- **Named dashboard URLs.** `[ResourceUrl(name, url)]` adds a URL, absolute or relative to an endpoint, and
  `[EndpointUrl(endpoint)]` renames an endpoint's own URL. Each becomes a bindable `ResourceKitUrl` option
  (`<HostKit>:<Kit>:Urls:<Name>`). Unlike Aspire's relative `WithUrl("/path")`, which rewrites every
  endpoint URL, a relative `ResourceKitUrl` adds one URL for one endpoint. Manual kits override
  `ResourceKitBase.Urls`, and any builder can call `WithResourceKitUrls(...)`.
- **Diagnostics SG0021–SG0031** for groups and URLs, including cycle detection. No group can become its own
  ancestor or member, at declaration, generation or runtime.
- **Parent and child resource kits** (issue #57). Declare `Parent = typeof(TParentKit)` on
  `[ResourceDefinition]` to give the child a typed `Parent` and the parent a typed child property. The host
  constructs parents before children, validates the ownership graph before creating Aspire resources,
  builds in parent-before-child order, and inherits enablement down the hierarchy. Child options nest under
  the parent (`<HostKit>:<Parent>:<Child>`). A child with no `[InGroup]` inherits its parent's primary group.
  See [Parent and child resource kits](docs/wiki/concepts/Hierarchies.md).
- **Diagnostics SG0032–SG0038** for self-parenting, parent cycles, unavailable or non-kit parents, child
  property collisions, duplicate child property names, and generated `Parent` member collisions. Invalid
  graphs block generation; manual graphs are rejected at runtime before resource creation.
- **SG0039** warns when a child's explicit primary group differs from its parent's. The child still builds,
  but visual placement follows its own group (or an existing Aspire parent chain), which is easy to miss.
- **SG0040** (Info) and a "Use the resource kit directly" code fix simplify
  `Parent.ResourceBuilder.AddDatabase(...)` to `Parent.AddDatabase(...)`; a resource kit already implements
  `IResourceBuilder<TResource>`.

### Changed

- **Breaking: .NET 10 is now the minimum.** The `net8.0` and `net9.0` legs are removed, so a consuming
  AppHost must be on .NET 10 or .NET 11; the package ships `lib/net10.0` (the floor) and `lib/net11.0`
  (the newest leg). Both legs declare the `Microsoft.Extensions.*` 10.x servicing band — the net11.0
  leg deliberately does not raise a .NET 10 consumer's floor.
- **.NET 11 GA toolchain** — SDK `11.0.100`, `Purview.BuildSdk` 2.0.1, `Aspire.AppHost.Sdk` 13.6.5,
  `Purview.SourceGeneratorFramework` 2.0.0, `Purview.Telemetry.SourceGenerator` 6.0.0, TUnit 1.83.0,
  `Microsoft.Extensions.*` at the 10.0.15 / 10.11.0 servicing band, and SourceLink 11.0.100. The
  net11.0 leg opts into Runtime Async explicitly (`PurviewRuntimeAsync=true`), because `Purview.BuildSdk`
  2.0.1 made it opt-in after 2.0.0 defaulted it on, and takes the SDK's `MemorySafetyRules=2` default;
  `Aspire.Hosting` 13.6.5 also takes the security fix the previous pin lacked. The test suite runs on
  both frameworks, with `--timeout`, `--maximum-failed-tests` and per-module report directories.
- **Repository guardrails** — `.config/architecture-policy.json` plus
  `src/tests/Repository.UnitTests/ArchitectureTests.cs` enforce the dependency direction between the
  runtime, the Roslyn components and the samples; `just verify-consumers` packs the package and builds
  a real consumer against it (one that installs it by `PackageReference` and is generated into, which
  no test in this repository previously proved); and `PackageToolchainTests` fails the build if a
  `net8.0`/`net9.0` declaration reappears or a `Microsoft.Extensions.*` reference drifts into the
  11.x band. The decision record for the feature adoption and the union/`closed` assessment is
  [`docs/wiki/project/Toolchain.md`](docs/wiki/project/Toolchain.md).
- **Agent skill delivery documented correctly** — `README.md` no longer claims the package installs skills
  into a consuming repository on build. That mirror was removed in `Purview.BuildSdk` 1.0.6; the skills CLI
  is the only installer.

### Removed

- **mkdocs site configuration** — `mkdocs.yml` and the mkdocs-only navigation pages (`index.md`,
  `Home.md`, `_Sidebar.md`) are removed. The `docs/wiki` topic pages remain the source consumed by
  <https://purview.dev/docs/aspire-resourcekit/>.

### Fixed

- **PR validation and the release run the full test suite.** `.config/purview-build.json` deliberately
  uses the `/*/*/*/*` filter, so both pipelines execute every test project — including
  `ResourceKit.IntegrationTests` — on both target frameworks, one project at a time so the Docker-heavy
  AppHost suite does not compete with the Roslyn suites. `PipelineTests` fails if a workflow narrows the
  filter or disables tests. The integration suite also starts its AppHost fixtures serially and gives
  each target-framework test app a disjoint Aspire target-port range, so two AppHosts can no longer be
  handed the same target port and fail with `address already in use` — the release-pipeline failure
  that a PR on the same commit did not reproduce.

- **The repository builds without the Aspire CLI installed.** `Example.AppHost` and
  `Example.ManualAppHost` set `AspireUseCliBundle=true`, which makes a *build* require a resolvable CLI
  bundle: with none present, `Aspire.Hosting.AppHost.targets` runs `dnx aspire.cli@<version> setup` once per
  AppHost, so one solution build restores and extracts the same CLI twice, and the loser dies on the
  locked NuGet cache file with exit code 1. MSBuild reports that only as ASPIRE009 ("Automatic Aspire CLI
  bundle setup failed with exit code 1"), which failed the release pipeline on sources the PR pipeline had
  just built — a race, so it passed some runs and failed others. Both examples now build against the
  NuGet-delivered DCP and dashboard packages (`AspireUseCliBundle=false`, ASPIRE010 suppressed as
  deliberate), which is unchanged for running them; `ExampleAppHostTests` keeps the opt-in out of the
  project files.

## [1.0.0] - 2026-09-29

The first stable release of `Purview.Aspire.ResourceKit`.

### Added

- **Host kits** — `[HostKit]` marks the single host kit per compilation and generates the host base
  class, per-resource properties, typed host and resource options, and an AppHost extension method
  (`Add<HostKit>()`, for example `AddAspireResourceKit()`).
- **Resource kits** — `[ResourceDefinition]` and `[ResourceDefinition<TResource>]` mark resource kit
  classes; the generator emits the `sealed partial` skeleton, the `ResourceKitBase<TResource>` base,
  and the constructor/options wiring.
- **Predictable lifecycle** — `Build`/`BuildResource(...)` constructs each resource and
  `Configure`/`ConfigureResource()` wires resources together afterwards.
- **Enablement** — `IsEnabled` (persisted toggle, usually from generated options) and
  `IsResourceEnabled(builder)` (runtime hook) decide participation before resource construction.
- **Typed options** — generated `sealed partial` host and resource option types that bind from
  configuration, can be extended with partial classes, and are registered with `ValidateOnStart()`.
- **`OptionsHelper`** — strongly typed assignment expressions plus binder-style flattening
  (`Assign`, `AsEnvironmentVariables`, `Environment`, `Override`, `Ignore`, `PathFor`,
  `SectionNameFor`) for tests and scenario toggles.
- **Project resources** — first-class support for `AddProject<T>()`, including Aspire-generated
  `Projects.*` metadata types, with dedicated generator and analyzer validation.
- **Diagnostics SG0001–SG0020** — model validation reported by the bundled analyzer, an IDE code fix
  ("Split into separate assignments") for SG0020, and automatic `CS8618` suppression for
  non-nullable `IResourceBuilder<T>` properties.
- **Bundled agent skill** — `aspire-apphost-to-resourcekit`, auto-installed into consuming
  repositories under `.agents/skills/**` on build (opt out with
  `<EnableAgentFolderInPackage>false</EnableAgentFolderInPackage>`).

### Changed

- Host wiring is generated from attributes by default; the manual `HostKitBase<THostKit>` /
  `ResourceKitBase<THostKit, TResource>` composition pattern remains fully supported for teams that
  want explicit control.

### Diagnostics

| ID | Severity | Description |
| --- | --- | --- |
| SG0001 | Error | Class must be `partial` |
| SG0002 | Info | No resources defined for the host kit |
| SG0003 | Warning | No host kit defined (but resources exist) |
| SG0004 | Error | Multiple `[HostKit]` classes defined |
| SG0005 | Error | Duplicate resource property name |
| SG0006 | Error | Resource must derive from the expected generated base |
| SG0007 | Error | Resource name could not be derived and no `Name` was specified |
| SG0008 | Error | Explicit `PropertyName` is not a valid C# identifier |
| SG0009 | Error | Missing `IServiceCollection` type dependency |
| SG0010 | Error | Missing configuration binder dependency |
| SG0011 | Error | Missing options configuration extensions dependency |
| SG0012 | Error | Non-empty constructors are not supported on attributed classes |
| SG0013 | Error | Mixed `ResourceDefinition` attribute usage on one class |
| SG0014 | Error | Non-generic `ResourceDefinition` requires an explicit compatible base |
| SG0015 | Error | Generic `ResourceDefinition<TResource>` must not declare an explicit base |
| SG0016 | Error | No Aspire resource type could be inferred/found |
| SG0017 | Warning | `IResourceBuilder<T>` property is never assigned (execution-only) |
| SG0018 | Warning | Project resource kit does not add the declared project via `AddProject<T>()` (execution-only) |
| SG0019 | Warning | Project resource kit explicit base does not use `ProjectResource` (execution-only) |
| SG0020 | Error | `OptionsHelper.Assign` action sets more than one property path |

SG0001–SG0016 block generation; SG0017–SG0019 are execution-only warnings that never block
generation, so a resource kit with incomplete wiring is still generated.

[3.0.0]: https://github.com/purview-dev/aspire-resourcekit/releases/tag/v3.0.0
[1.0.0]: https://github.com/purview-dev/aspire-resourcekit/releases/tag/v1.0.0
