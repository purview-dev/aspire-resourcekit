namespace Purview.Aspire.ResourceKit.SourceGeneration;

/// <summary>
/// Asserts the structure and content of the host app source emitted by
/// <see cref="HostKitGenerator"/> for a range of host app / app resource configurations.
/// </summary>
public partial class GeneratedSourceContentTests : ResourceKitSourceGeneratorTestBase<HostKitGenerator>
{
	[Test]
	public async Task Generate_GivenHostKitWithGenerateOptionsDisabled_DoesNotEmitOptionsClass(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source = TestHelper.GenerateSources(generateOptions: false);

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		var generated = result.GetSource();
		await Assert
			.That(generated)
			.DoesNotContain(TestingTypeLibrary.Testing.HostKitNamespace.DefaultHostKitType + "Options()");
		await Assert
			.That(generated)
			.DoesNotContain(TestingTypeLibrary.Testing.ResourceKitNamespace.DefaultResourceKitType + "Options()");
	}

	[Test]
	public async Task Generate_GivenGenericResourceDefinitionWithoutExplicitBase_AutoInheritsGeneratedHostResourceBase(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source = TestHelper.GenerateSources(resourceKitBase: null);

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains(
				$"{TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>"
			);
	}

	[Test]
	public async Task Generate_GivenResourceDefinedKits_EmitsModeOptionDefaultingToAll(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source = TestHelper.GenerateSources();

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains(
				$"public {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode} Mode {{ get; set; }} = {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.All;"
			);
	}

	[Test]
	public async Task Generate_GivenResourceDefinedKits_EmitsModeOverrideSourcedFromOptions(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source = TestHelper.GenerateSources();

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains(
				$"protected override {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode} Mode => Options.Mode;"
			);
	}

	[Test]
	public async Task Generate_GivenHostKitWithModeConstructorArgument_EmitsHostOptionsModeDefault(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit({TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.LocalDevelopment)]
	partial class TestingHostKit;
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains(
				$"public {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode} Mode {{ get; set; }} = {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.LocalDevelopment;"
			);
	}

	[Test]
	public async Task Generate_GivenGenerateOptionsDisabledWithModeProperty_EmitsModeOverrideFromAttribute(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit(GenerateOptions = false, Mode = {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.Publish)]
	partial class TestingHostKit;
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains(
				$"protected override {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode} Mode => {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.Publish;"
			);
	}

	[Test]
	public async Task Generate_GivenResourceDefinitionWithModeConstructorArgument_EmitsConfiguredModeDefault(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	partial class TestingHostKit;

	[ResourceDefinition<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>({TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.Publish)]
	partial class RedisResourceKit
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains($"= {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode}.Publish;");
	}

	[Test]
	public async Task Generate_GivenHostKit_EmitsLifecyclePartialMethods(CancellationToken cancellationToken)
	{
		// Arrange
		var source = TestHelper.GenerateSources();

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains("partial void OnPreBuild(global::Aspire.Hosting.IDistributedApplicationBuilder builder);");
		await Assert
			.That(generated)
			.Contains("partial void OnPostBuild(global::Aspire.Hosting.IDistributedApplicationBuilder builder);");
		await Assert.That(generated).Contains("partial void OnPreConfigure();");
		await Assert.That(generated).Contains("partial void OnPostConfigure();");
	}

	[Test]
	public async Task Generate_GivenHostKit_BuildInvokesLifecycleHooksInExpectedOrder(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source = TestHelper.GenerateSources();

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		var generated = result.GetSource();
		var preBuildIndex = generated.IndexOf("OnPreBuild(builder);", StringComparison.Ordinal);
		var addResourceIndex = generated.IndexOf("AddResource(", StringComparison.Ordinal);
		var baseBuildIndex = generated.IndexOf("base.Build(builder);", StringComparison.Ordinal);
		var postBuildIndex = generated.IndexOf("OnPostBuild(builder);", StringComparison.Ordinal);
		var onBuiltIndex = generated.IndexOf("onBuilt?.Invoke(this, builder);", StringComparison.Ordinal);

		await Assert.That(preBuildIndex).IsGreaterThan(-1);
		await Assert.That(addResourceIndex).IsGreaterThan(preBuildIndex);
		await Assert.That(baseBuildIndex).IsGreaterThan(addResourceIndex);
		await Assert.That(postBuildIndex).IsGreaterThan(baseBuildIndex);
		await Assert.That(onBuiltIndex).IsGreaterThan(postBuildIndex);
	}

	[Test]
	public async Task Generate_GivenHostKit_ConfigureInvokesLifecycleHooksInExpectedOrder(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source = TestHelper.GenerateSources();

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		var generated = result.GetSource();
		var preConfigureIndex = generated.IndexOf("OnPreConfigure();", StringComparison.Ordinal);
		var baseConfigureIndex = generated.IndexOf("base.Configure();", StringComparison.Ordinal);
		var postConfigureIndex = generated.IndexOf("OnPostConfigure();", StringComparison.Ordinal);
		var onConfiguredIndex = generated.IndexOf("onConfigured?.Invoke(this);", StringComparison.Ordinal);

		await Assert.That(preConfigureIndex).IsGreaterThan(-1);
		await Assert.That(baseConfigureIndex).IsGreaterThan(preConfigureIndex);
		await Assert.That(postConfigureIndex).IsGreaterThan(baseConfigureIndex);
		await Assert.That(onConfiguredIndex).IsGreaterThan(postConfigureIndex);
	}

	[Test]
	public async Task Generate_GivenExplicitBaseClass_CorrectlyGenerates(CancellationToken cancellationToken)
	{
		// Arrange
		TypeIdentity resourceKit = new("RedisResourceKit", "Testing");
		var sources = TestHelper.GenerateSources(
			resourceKit: resourceKit,
			resourceKitBase: TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase.MakeGeneric(
				TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource
			)
		);

		// Act
		using var result = await GenerateAsync(sources, cancellationToken);

		// Assert
		var generated = result.GetSource();
		await Assert.That(generated).Contains($"public RedisResourceKit(");
	}

	[Test]
	public async Task Generate_GivenNoExplicitBaseClass_CorrectlyGenerates(CancellationToken cancellationToken)
	{
		// Arrange
		var source =
			@$"
namespace Testing;

[HostKit]
public partial class TestingHostKit;

[ResourceDefinition<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>]
public partial class RedisResourceKit
{{
	{TestHelper.GenerateBuildResourceMethod()}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert
			.That(generated)
			.Contains(
				$"partial class RedisResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>"
			);
	}

	[Test]
	public async Task Generate_GivenHostKitWithMultipleResources_GeneratesExpectedResourcesList(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var buildResourceMethod = TestHelper.GenerateBuildResourceMethod();
		var source =
			@$"
using {TypeLibrary.Purview.Aspire.ResourceKit.HostKitAttribute.Namespace};
using {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase.Namespace};

namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition(""redis"")]
	public partial class RedisResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase.Name}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{buildResourceMethod}
	}}

	[ResourceDefinition(""sql"")]
	public partial class SqlServerResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase.Name}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{buildResourceMethod}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains("public global::Testing.RedisResourceKit Redis");
		await Assert.That(generated).Contains("public global::Testing.SqlServerResourceKit SqlServer");
		await Assert.That(generated).Contains("Redis = new(this, Options.Redis);");
		await Assert.That(generated).Contains("SqlServer = new(this, Options.SqlServer);");
		await Assert.That(generated).Contains("AddResource(Redis);");
		await Assert.That(generated).Contains("AddResource(SqlServer);");
	}

	[Test]
	public async Task Generate_GivenResourceWithNameOverride_UsesNameOverrideWithTypeBasedProperty(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition(""my-redis"")]
	public partial class RedisResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert
			.That(generated.Contains("public const string SectionName = \"Redis\";", StringComparison.Ordinal))
			.IsFalse();
	}

	[Test]
	public async Task Generate_GivenResourceWithPropertyNameOverride_GeneratesCustomProperty(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition(PropertyName = ""MyRedis"")]
	public partial class RedisResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains("public global::Testing.RedisResourceKit MyRedis");
		await Assert
			.That(generated.Contains("public const string SectionName = \"MyRedis\";", StringComparison.Ordinal))
			.IsFalse();
		await Assert.That(generated).Contains("MyRedis = new(this, Options.MyRedis);");
	}

	[Test]
	public async Task Generate_GivenResourceWithoutName_InitializesEmptyNameButTypeBasedProperty(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition]
	public partial class RedisResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}

	[ResourceDefinition]
	public partial class SqlServerResource : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert
			.That(generated.Contains("public const string SectionName = \"Redis\";", StringComparison.Ordinal))
			.IsFalse();
		await Assert
			.That(generated.Contains("public const string SectionName = \"SqlServer\";", StringComparison.Ordinal))
			.IsFalse();
	}

	[Test]
	public async Task Generate_GivenResourceNameWithSeparators_DerivesTypeBasedPropertyName(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition(""azure-storage"")]
	public partial class AzureStorageResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains("public global::Testing.AzureStorageResourceKit AzureStorage");
		await Assert.That(generated).Contains("AzureStorage = new(this, Options.AzureStorage);");
	}

	[Test]
	public async Task Generate_GivenResourceTypeEndsWithResourceKitOrKit_AutoPropertyNameTrimsSuffix(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition]
	public partial class CacheResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}

	[ResourceDefinition]
	public partial class SecretsKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains("public global::Testing.CacheResourceKit Cache");
		await Assert.That(generated).Contains("public global::Testing.SecretsKit Secrets");
		await Assert
			.That(generated.Contains("public const string SectionName = \"Cache\";", StringComparison.Ordinal))
			.IsFalse();
		await Assert
			.That(generated.Contains("public const string SectionName = \"Secrets\";", StringComparison.Ordinal))
			.IsFalse();
	}

	[Test]
	public async Task Generate_GivenLowercaseResourceName_AutoPropertyNameUsesResourceTypeCasing(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit]
	public partial class TestingHostKit;

	[ResourceDefinition(""keyvault"")]
	public partial class KeyVaultResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		 {TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains("public global::Testing.KeyVaultResourceKit KeyVault");
		await Assert.That(generated).Contains("KeyVault = new(this, Options.KeyVault);");
	}

	[Test]
	public async Task Generate_GivenResourcesInDifferentNamespace_GeneratesHostNamespaceAndQualifiedResourceProperties(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		var source =
			@$"
namespace Testing.Host
{{
	[HostKit]
	public partial class TestingHostKit;
}}

namespace Testing.Resources
{{
	[ResourceDefinition(""redis"")]
	public partial class RedisResourceKit : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		 {TestHelper.GenerateBuildResourceMethod()}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var assembly = await Assert.That(result.CompilationResult.Assembly).IsNotNull();
		var types = assembly.GetExportedTypes();

		var hostKitType = await Assert.That(types).HasSingleItem(static m => m.Name == "TestingHostKit");
		var redisResourceKitType = await Assert.That(types).HasSingleItem(static m => m.Name == "RedisResourceKit");

		await Assert.That(hostKitType.Namespace).IsEqualTo("Testing.Host");
		await Assert.That(redisResourceKitType.Namespace).IsEqualTo("Testing.Resources");
	}

	[Test]
	public async Task Generate_GivenHostKit_UsesGeneratedBindingAndModeOverride(CancellationToken cancellationToken)
	{
		// Arrange
		const string source = """
			namespace Testing
			{
				[HostKit]
				partial class TestingHostKit;
			}
			""";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();
		var generated = result.GetSource();
		await Assert.That(generated).Contains("ModeOverride { get; set; }");
		await Assert.That(generated).Contains("ModeOverride => Options.ModeOverride;");
		await Assert.That(generated).Contains("internal void Bind(");
		await Assert.That(generated).Contains("ResourceKitOptionsBinding.TryParseEnum");
		await Assert.That(generated).DoesNotContain(".BindConfiguration(");
		await Assert.That(generated).DoesNotContain(".Get<global::Testing.TestingHostKit.TestingHostKitOptions>");
	}

	[Test]
	[Skip(
		"This test is skipped because the current implementation does not support custom base class names for HostKit."
	)]
	public async Task Generate_GivenHostKitWithNameOverride_UsesCustomBaseClassName(CancellationToken cancellationToken)
	{
		// Arrange
		var source =
			@$"
namespace Testing
{{
	[HostKit(Name = ""Custom"")]
	public partial class TestingHostKit;

	[ResourceDefinition(""redis"")]
	public partial class RedisResourceKit : CustomResourceBase<{TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource}>
	{{
		{TestHelper.GenerateBuildResourceMethod()}
	}}

	public abstract class CustomResourceBase<TResource> : {TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase}<TResource>
		where TResource : class, IResource
	{{
		protected CustomResourceBase(TestingHostKit hostKit, string? name) : base(hostKit, name)
		{{
		}}
	}}
}}
";

		// Act
		using var result = await GenerateAsync(source, cancellationToken);

		// Assert
		await Assert.That(result).HasNoErrorDiagnostics();

		var generated = result.GetSource();
		await Assert.That(generated).Contains("abstract class CustomResourceBase<TResource>");
		await Assert.That(generated).Contains("sealed partial class TestingHostKitOptions");
		await Assert.That(generated).Contains("ValidateOnStart();");
		await Assert.That(generated).Contains("AddAspireResourceKit");
		await Assert.That(generated).Contains("public global::Testing.RedisResourceKit Redis");
	}

	[Test]
	public async Task Generate_GivenHostKitInGlobalNamespace_GeneratesWithoutNamespaceWrapper(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		const string globalHostKitTypeName = "GlobalHostKit";
		const string redisResourceKitTypeName = "RedisResourceKit";

		var sources = TestHelper.GenerateSources(
			hostKit: new(globalHostKitTypeName, null),
			resourceKit: new(redisResourceKitTypeName, null),
			resourceKitBase: TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase.MakeGeneric(
				TestingTypeLibrary.Purview.Aspire.ResourceKit.DefaultAspireResource
			)
		);

		// Act
		using var result = await GenerateAsync(sources, cancellationToken);
		var types = result.CompilationResult.Assembly!.GetExportedTypes();

		var globalHostKitType = types.SingleOrDefault(static m => m.Name == globalHostKitTypeName);
		var redisResourceKitType = types.SingleOrDefault(static m => m.Name == redisResourceKitTypeName);

		// Assert
		await Assert.That(globalHostKitType).IsNotNull();
		await Assert.That(redisResourceKitType).IsNotNull();

		await Assert.That(globalHostKitType.Namespace).IsNull();
		await Assert.That(redisResourceKitType.Namespace).IsNull();
	}
}
