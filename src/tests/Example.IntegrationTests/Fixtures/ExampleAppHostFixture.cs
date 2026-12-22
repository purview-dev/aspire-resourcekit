using Projects;
using Purview.Aspire.ResourceKit.Example.AppHost.AppModels;

namespace Purview.Aspire.ResourceKit.Example.Fixtures;

public sealed class ExampleAppHostFixture : ExampleAppHostFixtureBase<Example_AppHost>
{
	readonly string _databaseName = $"ExampleAppHostFixture_{Guid.NewGuid():N}";
	readonly string _containerName = $"example-app-host-fixture-{Guid.NewGuid():N}";

	protected override string[] Args =>
		OptionsHelper
			.Assign<ExampleHostKit.ExampleHostKitOptions>(
				o => o.Postgres.Database.DatabaseName = _databaseName,
				o => o.AzureStorage.Container.ContainerName = _containerName
			)
			.Build();
}
