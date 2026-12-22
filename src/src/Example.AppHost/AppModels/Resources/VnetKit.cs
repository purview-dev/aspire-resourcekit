using Aspire.Hosting.Azure;
using Purview.Aspire.ResourceKit.Example.AppHost.AppModels.Groups;

namespace Purview.Aspire.ResourceKit.Example.AppHost.AppModels.Resources;

[ResourceDefinition<AzureVirtualNetworkResource>(Platform.ResourceKits.VNet, ResourceKitMode.Publish)]
[InGroup<DataGroup>]
sealed partial class VNetKit
{
	protected override IResourceBuilder<AzureVirtualNetworkResource> BuildResource(
		IDistributedApplicationBuilder builder
	) => builder.AddAzureVirtualNetwork(Name);
}
