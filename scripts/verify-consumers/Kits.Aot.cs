using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Purview.Aspire.ResourceKit;

// Compiles with the AOT/trimming analyzers enabled, so the generated host, options binder and
// options classes must be reflection-free on the published AppHost path.
[HostKit]
partial class AotConsumerHostKit;

[ResourceDefinition<ParameterResource>("p")]
partial class ParameterKit
{
	partial class ParameterKitOptions
	{
		public string CustomValue { get; set; } = "value";
	}

	protected override IResourceBuilder<ParameterResource> BuildResource(IDistributedApplicationBuilder builder) =>
		builder.AddParameter(Name, Options.CustomValue);
}
