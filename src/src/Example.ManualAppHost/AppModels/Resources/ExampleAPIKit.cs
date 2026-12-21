using Aspire.Hosting.Dotnet;

namespace Purview.Aspire.ResourceKit.Example.ManualAppHost.AppModels.Resources;

sealed partial class ExampleAPIKit(ExampleHostKit hostKit)
	: ResourceKitBase<ExampleHostKit, DotnetProjectResource>(hostKit, Platform.ResourceKits.API)
{
	protected override IEnumerable<ResourceKitUrl> Urls =>
		[
			new() { Url = Platform.EndpointsDefinitions.Health, DisplayText = "Health" },
			new() { Endpoint = "https", DisplayText = "API" },
		];

	protected override IResourceBuilder<DotnetProjectResource> BuildResource(IDistributedApplicationBuilder builder) =>
		builder.AddDotnetProject(Name, AppHostProjects.Api.Path);

	protected override void ConfigureResource()
	{
		if (HostKit.PublishMarker.IsEnabled)
			ResourceBuilder.WithEnvironment("PUBLISH_MARKER", HostKit.PublishMarker);

		ResourceBuilder.WithReference(HostKit.PostgresDatabase).WaitFor(HostKit.PostgresDatabase);
		ResourceBuilder.WithReference(HostKit.AzureStorage.Container).WaitFor(HostKit.AzureStorage.Container);

		if (HostKit.KeyVault.IsEnabled)
			ResourceBuilder.WithReference(HostKit.KeyVault).WaitFor(HostKit.KeyVault);

		if (HostKit.Redis.IsEnabled)
			ResourceBuilder.WithReference(HostKit.Redis).WaitFor(HostKit.Redis);
	}
}
