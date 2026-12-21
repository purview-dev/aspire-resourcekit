using Aspire.Hosting.Azure;

namespace Purview.Aspire.ResourceKit.Example.AppHost.AppModels.Resources;

[ResourceDefinition<AzureBlobStorageContainerResource>(
	Platform.ResourceKits.AzureStorageBlobContainer,
	PropertyName = "Container",
	Parent = typeof(AzureStorageKit)
)]
sealed partial class AzureStorageBlobContainerKit
{
	protected override IResourceBuilder<AzureBlobStorageContainerResource> BuildResource(
		IDistributedApplicationBuilder builder
	) => Parent.AddBlobContainer(Name, Options.ContainerName);

	partial class AzureStorageBlobContainerKitOptions
	{
		public string ContainerName { get; set; } = "container";
	}
}
