namespace Purview.Aspire.ResourceKit.SourceGeneration.Helpers;

[GenerateTypeLibrary]
static partial class TypeLibraryGenerator
{
	// Generated type information...
	public static readonly string[] TrimSuffixes = ["ResourceKit", "Resource", "Kit"];

	public static readonly string[] GroupTrimSuffixes = ["ResourceGroup", "Group"];

	public const string OptionsBaseClassSuffix = "Options";

	public const string PurviewAspireResourceKitNamespace = "Purview.Aspire.ResourceKit";

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity HostKitAttribute = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceDefinitionAttribute = default;

	[TypeRef(nameof(ResourceDefinitionAttribute), PurviewAspireResourceKitNamespace, 1, true)]
	static readonly TypeIdentity GenericResourceDefinitionAttribute = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceGroupAttribute = default;

	[TypeRef(nameof(ResourceGroupAttribute), PurviewAspireResourceKitNamespace, 1, true)]
	static readonly TypeIdentity GenericResourceGroupAttribute = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity InGroupAttribute = default;

	[TypeRef(nameof(InGroupAttribute), PurviewAspireResourceKitNamespace, 1, true)]
	static readonly TypeIdentity GenericInGroupAttribute = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceUrlAttribute = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity EndpointUrlAttribute = default;

	// Library types
	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity IHostKit = default;

	[TypeRef(PurviewAspireResourceKitNamespace, 1, true)]
	static readonly TypeIdentity HostKitBase = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceKitBase = default;

	[TypeRef(PurviewAspireResourceKitNamespace, 1, true)]
	static readonly TypeIdentity IResourceKit = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceKitMode = default;

	[TypeRef(PurviewAspireResourceKitNamespace, 1, true)]
	static readonly TypeIdentity ResourceKitGroup = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceKitGroupResource = default;

	[TypeRef(PurviewAspireResourceKitNamespace, IncludeInGetTypes = true)]
	static readonly TypeIdentity ResourceKitUrl = default;

	// Other required types
	[TypeRef("Microsoft.Extensions.Configuration")]
	static readonly TypeIdentity ConfigurationBinder = default;

	[TypeRef("Microsoft.Extensions.Configuration")]
	static readonly TypeIdentity IConfiguration = default;

	// Required for Options
	[TypeRef("Microsoft.Extensions.Options")]
	static readonly TypeIdentity OptionsBuilder = default;

	// Aspire types.
	[TypeRef("Aspire.Hosting.ApplicationModel")]
	static readonly TypeIdentity IResource = default;

	[TypeRef("Aspire.Hosting.ApplicationModel", 1)]
	static readonly TypeIdentity IResourceBuilder = default;

	// Aspire 17 Project V2. Declared by metadata name so a consumer that does not reference
	// Aspire.Hosting.Dotnet simply never resolves it.
	[TypeRef("Aspire.Hosting.Dotnet")]
	static readonly TypeIdentity DotnetProjectResource = default;

	// The JavaScript app base type, resolved by metadata name. A consumer that does not reference
	// Aspire.Hosting.JavaScript simply never resolves it, so ResourcePath stays dotnet-only there.
	[TypeRef("Aspire.Hosting.JavaScript")]
	static readonly TypeIdentity JavaScriptAppResource = default;

	// The JavaScript app types whose Add* method needs only a name and a directory (the run script defaults
	// to "dev"), so ResourceKit can generate BuildResource from ResourcePath alone.
	[TypeRef("Aspire.Hosting.JavaScript")]
	static readonly TypeIdentity ViteAppResource = default;

	[TypeRef("Aspire.Hosting.JavaScript")]
	static readonly TypeIdentity NextJsAppResource = default;

	[TypeRef("Aspire.Hosting.JavaScript")]
	static readonly TypeIdentity NodeAppResource = default;

	[TypeRef("Aspire.Hosting.JavaScript")]
	static readonly TypeIdentity BunAppResource = default;

	[TypeRef("Aspire.Hosting.JavaScript")]
	static readonly TypeIdentity DenoAppResource = default;

	// The extension classes a generated BuildResource calls through, fully qualified so the generated
	// source never depends on the consumer's usings.
	[TypeRef("Aspire.Hosting")]
	static readonly TypeIdentity DotnetProjectHostingExtensions = default;

	[TypeRef("Aspire.Hosting")]
	static readonly TypeIdentity JavaScriptHostingExtensions = default;

	[TypeRef("Aspire.Hosting.ApplicationModel")]
	static readonly TypeIdentity IResourceWithEndpoints = default;

	[TypeRef("Aspire.Hosting.ApplicationModel")]
	static readonly TypeIdentity UrlDisplayLocation = default;

	[TypeRef("System.Collections.Generic", 1)]
	static readonly TypeIdentity IEnumerable = default;

	[TypeRef("Aspire.Hosting.ApplicationModel")]
	static readonly TypeIdentity ResourceAnnotations = default;

	[TypeRef("Aspire.Hosting")]
	static readonly TypeIdentity IDistributedApplicationBuilder = default;

	// Other useful types
	[TypeRef("System.ComponentModel.DataAnnotations")]
	static readonly TypeIdentity RequiredAttribute = default;

	[TypeRef("System.ComponentModel")]
	static readonly TypeIdentity EditorBrowsableState = default;

	[TypeRef("System.ComponentModel")]
	static readonly TypeIdentity EditorBrowsableAttribute = default;
}
