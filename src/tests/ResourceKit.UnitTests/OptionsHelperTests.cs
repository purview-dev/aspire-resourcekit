using Purview.Aspire.ResourceKit.Models;

namespace Purview.Aspire.ResourceKit;

public sealed class OptionsHelperTests
{
	readonly string _aTestingValue = $"This is a test value - {Guid.NewGuid()}";

	[Test]
	public async Task Assign_GivenExplicitSectionName_UsesSectionOverride()
	{
		// Arrange
		const string sectionName = "SectionNameGoesHere";

		// Act
		var args = OptionsHelper
			.Assign<HostKitOptions>(
				sectionName,
				static c => c.Redis.IsEnabled = false,
				static c => c.Redis.Name = "PIES"
			)
			.Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(2);
		await Assert.That(args[0]).IsEqualTo("--SectionNameGoesHere:Redis:IsEnabled=false");
		await Assert.That(args[1]).IsEqualTo("--SectionNameGoesHere:Redis:Name=PIES");
	}

	[Test]
	public async Task Assign_WithNestedClasses_GeneratesCorrectSet()
	{
		// Arrange

		// Act
		var args = OptionsHelper
			.Assign<AContainerForNestedClasses.TestOptionsSettings>(
				static c => c.EnableFeatureA = false,
				static c => c.MoreOptions.EnableFeatureZ = false,
				static c => c.MoreOptions.EvenMore.EndOfTheLine = "PIES"
			)
			.Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(3);
		await Assert.That(args[0]).IsEqualTo("--TestOptions:EnableFeatureA=false");
		await Assert.That(args[1]).IsEqualTo("--TestOptions:MoreOptions:EnableFeatureZ=false");
		await Assert.That(args[2]).IsEqualTo("--TestOptions:MoreOptions:EvenMore:EndOfTheLine=PIES");
	}

	[Test]
	public async Task Assign_WithVariables_GeneratesCorrectSet()
	{
		// Arrange
		const bool featureAEnabled = false;

		// Act
		var args = OptionsHelper
			.Assign<AContainerForNestedClasses.TestOptionsSettings>(
				c => c.EnableFeatureA = featureAEnabled,
				c => c.MoreOptions.EnableFeatureZ = false,
				c => c.MoreOptions.EvenMore.EndOfTheLine = _aTestingValue
			)
			.Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(3);
		await Assert.That(args[0]).IsEqualTo("--TestOptions:EnableFeatureA=false");
		await Assert.That(args[1]).IsEqualTo("--TestOptions:MoreOptions:EnableFeatureZ=false");
		await Assert.That(args[2]).IsEqualTo($"--TestOptions:MoreOptions:EvenMore:EndOfTheLine={_aTestingValue}");
	}

	[Test]
	public async Task SectionNameFor_GivenSectionNameConst_ReturnsConstValue()
	{
		// Arrange
		const string expected = "PrivateSection";

		// Act
		var sectionName = OptionsHelper.SectionNameFor<PrivateSectionOptions>();

		// Assert
		await Assert.That(sectionName).IsEqualTo(expected);
	}

	[Test]
	public async Task SectionNameFor_GivenNoConstSection_TrimsKnownSuffix()
	{
		// Arrange

		// Act
		var fromOptions = OptionsHelper.SectionNameFor<ServiceOptions>();
		var fromSettings = OptionsHelper.SectionNameFor<ServiceSettings>();
		var fromConfiguration = OptionsHelper.SectionNameFor<ServiceConfiguration>();
		var fromConfig = OptionsHelper.SectionNameFor<ServiceConfig>();

		// Assert
		await Assert.That(fromOptions).IsEqualTo("Service");
		await Assert.That(fromSettings).IsEqualTo("Service");
		await Assert.That(fromConfiguration).IsEqualTo("Service");
		await Assert.That(fromConfig).IsEqualTo("Service");
	}

	[Test]
	public async Task SectionNameFor_GivenTypeNameOnlySuffix_UsesOriginalTypeName()
	{
		// Arrange

		// Act
		var sectionName = OptionsHelper.SectionNameFor<Options>();

		// Assert
		await Assert.That(sectionName).IsEqualTo("Options");
	}

	[Test]
	public async Task SectionNameFor_GivenTypeOverload_ReturnsSameAsGeneric()
	{
#pragma warning disable CA2263 // Prefer generic overload; this test intentionally exercises the Type overload.
		// Arrange

		// Act
		var fromType = OptionsHelper.SectionNameFor(typeof(ServiceOptions));
		var fromGeneric = OptionsHelper.SectionNameFor<ServiceOptions>();

		// Assert
		await Assert.That(fromType).IsEqualTo(fromGeneric);
		await Assert.That(fromType).IsEqualTo("Service");
#pragma warning restore CA2263
	}

	[Test]
	public async Task SectionNameFor_GivenGenericType_TrimsKnownSuffix()
	{
		// Arrange

		// Act
		var fromOpenGeneric = OptionsHelper.SectionNameFor(typeof(GenericServiceOptions<>));
		var fromClosedGeneric = OptionsHelper.SectionNameFor<GenericServiceOptions<int>>();

		// Assert
		await Assert.That(fromOpenGeneric).IsEqualTo("GenericService");
		await Assert.That(fromClosedGeneric).IsEqualTo("GenericService");
	}

	[Test]
	public async Task SectionNameFor_GivenGenericTypeWithConst_ReturnsConstValue()
	{
		// Arrange
		const string expected = "GenericSection";

		// Act
		var fromOpenGeneric = OptionsHelper.SectionNameFor(typeof(GenericSectionOptions<>));
		var fromClosedGeneric = OptionsHelper.SectionNameFor<GenericSectionOptions<int>>();

		// Assert
		await Assert.That(fromOpenGeneric).IsEqualTo(expected);
		await Assert.That(fromClosedGeneric).IsEqualTo(expected);
	}

	[Test]
	public async Task Assign_GivenNoSectionOverride_UsesSectionNameConstValue()
	{
		// Arrange

		// Act
		var args = OptionsHelper.Assign<PrivateSectionOptions>(static c => c.Redis.Name = "PIES").Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(1);
		await Assert.That(args[0]).IsEqualTo("--PrivateSection:Redis:Name=PIES");
	}

	[Test]
	public async Task Assign_GivenNoConstSection_RemovesKnownSuffix()
	{
		// Arrange

		// Act
		var fromOptions = OptionsHelper.Assign<ServiceOptions>(static c => c.Redis.Name = "PIES").Build();
		var fromSettings = OptionsHelper.Assign<ServiceSettings>(static c => c.Redis.Name = "PIES").Build();
		var fromConfiguration = OptionsHelper.Assign<ServiceConfiguration>(static c => c.Redis.Name = "PIES").Build();
		var fromConfig = OptionsHelper.Assign<ServiceConfig>(static c => c.Redis.Name = "PIES").Build();

		// Assert
		await Assert.That(fromOptions[0]).IsEqualTo("--Service:Redis:Name=PIES");
		await Assert.That(fromSettings[0]).IsEqualTo("--Service:Redis:Name=PIES");
		await Assert.That(fromConfiguration[0]).IsEqualTo("--Service:Redis:Name=PIES");
		await Assert.That(fromConfig[0]).IsEqualTo("--Service:Redis:Name=PIES");
	}

	[Test]
	public async Task Assign_GivenTypeNameOnlySuffix_UsesOriginalTypeName()
	{
		// Arrange

		// Act
		var args = OptionsHelper.Assign<Options>(static c => c.Redis.Name = "PIES").Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(1);
		await Assert.That(args[0]).IsEqualTo("--Options:Redis:Name=PIES");
	}

	[Test]
	public async Task Assign_GivenDeepAssignment_ProducesColonSeparatedInfiniteDepthPath()
	{
		// Arrange

		// Act
		var args = OptionsHelper.Assign<DeepOptions>(static c => c.Level1.Level2.Level3.Level4.Name = "PIES").Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(1);
		await Assert.That(args[0]).IsEqualTo("--Deep:Level1:Level2:Level3:Level4:Name=PIES");
	}

	[Test]
	public async Task Assign_GivenThreeAssignments_UsingParams_ProducesThreeArgs()
	{
		// Arrange

		// Act
		var args = OptionsHelper
			.Assign<HostKitOptions>(
				static c => c.Redis.IsEnabled = false,
				static c => c.Redis.Name = "PIES",
				static c => c.API.Name = "my-api"
			)
			.Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(3);
		await Assert.That(args[0]).IsEqualTo("--HostKit:Redis:IsEnabled=false");
		await Assert.That(args[1]).IsEqualTo("--HostKit:Redis:Name=PIES");
		await Assert.That(args[2]).IsEqualTo("--HostKit:API:Name=my-api");
	}

	[Test]
	public async Task Assign_GivenAssignmentsArray_UsesArrayAndSectionOverride()
	{
		// Arrange
		Action<HostKitOptions>[] assignments =
		[
			static c => c.Redis.IsEnabled = false,
			static c => c.Redis.Name = "PIES",
			static c => c.API.Name = "my-api",
		];

		// Act
		var args = OptionsHelper.Assign("CustomSection", assignments).Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(3);
		await Assert.That(args[0]).IsEqualTo("--CustomSection:Redis:IsEnabled=false");
		await Assert.That(args[1]).IsEqualTo("--CustomSection:Redis:Name=PIES");
		await Assert.That(args[2]).IsEqualTo("--CustomSection:API:Name=my-api");
	}

	[Test]
	public async Task Assign_ChainedMultipleTimes_CollectsAllEntries()
	{
		// Arrange

		// Act
		var args = OptionsHelper
			.Assign<HostKitOptions>(static c => c.Redis.Name = "redis-a")
			.Assign<HostKitOptions>(static c => c.API.Name = "api-a")
			.Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(2);
		await Assert.That(args[0]).IsEqualTo("--HostKit:Redis:Name=redis-a");
		await Assert.That(args[1]).IsEqualTo("--HostKit:API:Name=api-a");
	}

	[Test]
	public async Task Assign_GivenSingleActionSettingMultiplePaths_Throws()
	{
		// Arrange

		// Act
		var exception = await Assert
			.That(static () =>
				OptionsHelper
					.Assign<HostKitOptions>(static c =>
					{
						c.Redis.Name = "PIES";
						c.API.Name = "api-a";
					})
					.Build()
			)
			.Throws<InvalidOperationException>();

		// Assert
		await Assert.That(exception!.Message).Contains("Found 2 candidate paths");
		await Assert.That(exception!.Message).Contains("Redis:Name");
		await Assert.That(exception!.Message).Contains("API:Name");
	}

	[Test]
	public async Task PathFor_GivenSimpleSelector_ReturnsMemberPath()
	{
		// Arrange

		// Act
		var path = OptionsHelper.PathFor<SampleStoreOptions>(static f => f.CurrentKey);

		// Assert
		await Assert.That(path).IsEqualTo("CurrentKey");
	}

	[Test]
	public async Task PathFor_GivenNestedSelector_ReturnsDotSeparatedPath()
	{
		// Arrange

		// Act
		var path = OptionsHelper.PathFor<SampleStoreOptions>(static f => f.Nested.Value);

		// Assert
		await Assert.That(path).IsEqualTo("Nested.Value");
	}

	[Test]
	public async Task PathFor_GivenNestedSelectorWithNullForgivingOperator_ReturnsDotSeparatedPath()
	{
		// Arrange

		// Act
		var path = OptionsHelper.PathFor<SampleStoreOptions>(static f => f.Nested!.Value);

		// Assert
		await Assert.That(path).IsEqualTo("Nested.Value");
	}

	[Test]
	public async Task PathFor_GivenDeepSelector_ReturnsDotSeparatedPath()
	{
		// Arrange

		// Act
		var path = OptionsHelper.PathFor<DeepOptions>(static f => f.Level1.Level2.Level3.Level4.Name);

		// Assert
		await Assert.That(path).IsEqualTo("Level1.Level2.Level3.Level4.Name");
	}

	[Test]
	public async Task PathFor_GivenValueTypeSelector_ReturnsMemberPathWithoutBoxing()
	{
		// Arrange
		// The two-type-parameter overload is the non-boxing shape: TValue stays int rather than
		// becoming object?, so the compiler does not insert a boxing conversion into the expression.
		// Act
		var path = OptionsHelper.PathFor<SampleStoreOptions, int>(static f => f.Count);

		// Assert
		await Assert.That(path).IsEqualTo("Count");
	}

	[Test]
	public async Task PathFor_GivenInvalidSelector_Throws()
	{
		// Arrange

		// Act
		var exception = await Assert
			.That(static () => OptionsHelper.PathFor<SampleStoreOptions>(static f => f.Count + 1))
			.Throws<ArgumentException>();

		// Assert
		await Assert.That(exception!.Message).Contains("member access expression");
	}

	[Test]
	public async Task AsEnvironmentVariables_GivenEntries_ReturnsDictionaryWithDoubleUnderscoreKeys()
	{
		// Arrange

		// Act
		var envVars = OptionsHelper
			.Assign<HostKitOptions>(static c => c.Redis.Name = "PIES")
			.AsEnvironmentVariables()
			.Build();

		// Assert
		await Assert.That(envVars).ContainsKey("HostKit__Redis__Name");
		await Assert.That(envVars["HostKit__Redis__Name"]).IsEqualTo("PIES");
	}

	[Test]
	public async Task AsEnvironmentVariables_GivenMultipleEntries_ReturnsDictionaryWithAllEntries()
	{
		// Arrange

		// Act
		var envVars = OptionsHelper
			.Assign<HostKitOptions>(
				static c => c.Redis.IsEnabled = false,
				static c => c.Redis.Name = "PIES",
				static c => c.API.Name = "my-api"
			)
			.AsEnvironmentVariables()
			.Build();

		// Assert
		await Assert.That(envVars.Count).IsEqualTo(3);
		await Assert.That(envVars["HostKit__Redis__IsEnabled"]).IsEqualTo("false");
		await Assert.That(envVars["HostKit__Redis__Name"]).IsEqualTo("PIES");
		await Assert.That(envVars["HostKit__API__Name"]).IsEqualTo("my-api");
	}

	[Test]
	public async Task AsEnvironmentVariables_GivenExplicitSectionName_ReturnsDictionaryWithOverrideKey()
	{
		// Arrange
		const string sectionName = "CustomSection";

		// Act
		var envVars = OptionsHelper
			.Assign<HostKitOptions>(sectionName, static c => c.Redis.Name = "PIES")
			.AsEnvironmentVariables()
			.Build();

		// Assert
		await Assert.That(envVars).ContainsKey("CustomSection__Redis__Name");
		await Assert.That(envVars["CustomSection__Redis__Name"]).IsEqualTo("PIES");
	}

	[Test]
	public async Task Environment_GivenPopulatedOptions_FlattensNestedCollectionsAndDictionaries()
	{
		// Arrange
		HostKitOptions options = new()
		{
			Redis = new RedisOptions
			{
				Name = "redis-a",
				IsEnabled = true,
				Labels = { ["tier"] = "primary" },
			},
			RedisNodes = [new RedisOptions { Name = "redis-node-a", IsEnabled = false }],
			RedisMap =
			{
				["east"] = new RedisOptions { Name = "redis-east", IsEnabled = true },
			},
		};

		// Act
		var envVars = OptionsHelper.Environment(options).Build();

		// Assert
		await Assert.That(envVars["HostKit__Redis__Name"]).IsEqualTo("redis-a");
		await Assert.That(envVars["HostKit__Redis__IsEnabled"]).IsEqualTo("true");
		await Assert.That(envVars["HostKit__Redis__Labels__tier"]).IsEqualTo("primary");
		await Assert.That(envVars["HostKit__RedisNodes__0__Name"]).IsEqualTo("redis-node-a");
		await Assert.That(envVars["HostKit__RedisNodes__0__IsEnabled"]).IsEqualTo("false");
		await Assert.That(envVars["HostKit__RedisMap__east__Name"]).IsEqualTo("redis-east");
		await Assert.That(envVars["HostKit__RedisMap__east__IsEnabled"]).IsEqualTo("true");
	}

	[Test]
	public async Task Environment_GivenOverridesAndIgnores_AppliesOverridesAndRemovesIgnoredValues()
	{
		// Arrange
		HostKitOptions options = new()
		{
			Redis = new RedisOptions { Name = "redis-a", IsEnabled = true },
			API = new APIOptions { Name = "api-a" },
		};

		// Act
		var envVars = OptionsHelper
			.Environment(options)
			.Override(static o => o.Redis.Name = "redis-overridden")
			.Ignore(static o => o.API.Name)
			.Build();

		// Assert
		await Assert.That(envVars["HostKit__Redis__Name"]).IsEqualTo("redis-overridden");
		await Assert.That(envVars).DoesNotContainKey("HostKit__API__Name");
	}

	[Test]
	public async Task Environment_GivenValueTypeIgnore_RemovesValue()
	{
		// Arrange
		HostKitOptions options = new()
		{
			Redis = new RedisOptions { Name = "redis-a", IsEnabled = true },
		};

		// Act
		var envVars = OptionsHelper.Environment(options).Ignore(static o => o.Redis.IsEnabled).Build();

		// Assert
		await Assert.That(envVars).DoesNotContainKey("HostKit__Redis__IsEnabled");
		await Assert.That(envVars["HostKit__Redis__Name"]).IsEqualTo("redis-a");
	}

	[Test]
	public async Task Environment_GivenOptionsWithSectionNameConst_UsesSectionNameAsKeyPrefix()
	{
		// Arrange
		ChangeOpsServiceOptions options = new()
		{
			ServiceName = "migrator",
			DisplayName = "ChangeOps DbContext Migrator Service",
			DbMode = ChangeOpsDbMode.Postgres,
		};

		// Act
		var envVars = OptionsHelper
			.Environment(options)
			.Override(static s => s.ServiceName = "migrator-overridden")
			.Override(static s => s.DisplayName = "ChangeOps DbContext Migrator Service")
			.Build();

		// Assert
		await Assert.That(envVars["Services__ServiceName"]).IsEqualTo("migrator-overridden");
		await Assert.That(envVars["Services__DisplayName"]).IsEqualTo("ChangeOps DbContext Migrator Service");
		await Assert.That(envVars["Services__DbMode"]).IsEqualTo("Postgres");
		await Assert
			.That(envVars.Keys)
			.DoesNotContain(key => key.StartsWith("IReadOnlyDictionary", StringComparison.Ordinal));
	}

	[Test]
	public async Task Assign_GivenResourceKitMode_EmitsEnumMemberName()
	{
		// Arrange
		const string expected = "--Mode:Mode=Publish";

		// Act
		var args = OptionsHelper.Assign<ModeOptions>(static c => c.Mode = ResourceKitMode.Publish).Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(1);
		await Assert.That(args[0]).IsEqualTo(expected);
	}

	[Test]
	public async Task Environment_GivenResourceKitMode_EmitsEnumMemberName()
	{
		// Arrange
		const string expectedKey = "Mode__Mode";

		// Act
		var envVars = OptionsHelper.Environment(new ModeOptions { Mode = ResourceKitMode.LocalDevelopment }).Build();

		// Assert
		await Assert.That(envVars[expectedKey]).IsEqualTo("LocalDevelopment");
	}

	// A kit with [EndpointUrl] carries a ResourceKitUrl option, whose IsAbsolute is computed. A
	// get-only property can be neither assigned nor configured, so it is never a candidate path.
	[Test]
	public async Task Assign_GivenOptionsWithAComputedProperty_IgnoresIt()
	{
		// Arrange

		// Act
		var args = OptionsHelper.Assign<UrlOptions>(static c => c.UseDbGate = false).Build();

		// Assert
		await Assert.That(args.Length).IsEqualTo(1);
		await Assert.That(args[0]).IsEqualTo("--Url:UseDbGate=false");
	}

	[Test]
	public async Task Arguments_GivenPopulatedOptions_FlattensValuesInDeterministicPathOrder()
	{
		// Arrange
		ArgumentOptions options = new()
		{
			Name = "api",
			IsEnabled = true,
			Mode = ResourceKitMode.Publish,
			Url = new ResourceKitUrl { Endpoint = "https" },
			Items = ["a", "b"],
		};

		// Act
		var args = OptionsHelper.Arguments("Test", options).Build();

		// Assert
		string[] expected =
		[
			"--Test:IsEnabled=true",
			"--Test:Items:0=a",
			"--Test:Items:1=b",
			"--Test:Mode=Publish",
			"--Test:Name=api",
			"--Test:Url:DisplayLocation=SummaryAndDetails",
			"--Test:Url:Endpoint=https",
			"--Test:Url:IsEnabled=true",
		];
		await Assert.That(string.Join('\n', args)).IsEqualTo(string.Join('\n', expected));
	}

	[Test]
	public async Task Arguments_GivenOverridesAndIgnores_AppliesOverridesAndRemovesIgnoredValues()
	{
		// Arrange
		ArgumentOptions options = new() { Name = "api", IsEnabled = true };

		// Act
		var args = OptionsHelper
			.Arguments("Test", options)
			.Override(static o => o.Name = "api-overridden")
			.Ignore(static o => o.Url)
			.Build();

		// Assert
		await Assert.That(args).Contains("--Test:Name=api-overridden");
		await Assert.That(args).DoesNotContain(arg => arg.StartsWith("--Test:Url:", StringComparison.Ordinal));
	}

	[Test]
	public async Task Environment_GivenOptionsWithComputedProperty_DoesNotEmitComputedValue()
	{
		// Arrange
		ArgumentOptions options = new() { Url = new ResourceKitUrl { Endpoint = "https" } };

		// Act
		var environment = OptionsHelper.Environment("Test", options).Build();

		// Assert
		await Assert.That(environment.Keys).DoesNotContain("Test__Url__IsAbsolute");
	}

	sealed class ArgumentOptions
	{
		public string Name { get; set; } = "default";

		public bool IsEnabled { get; set; }

		public ResourceKitMode Mode { get; set; } = ResourceKitMode.All;

		public string? Optional { get; set; }

		public ResourceKitUrl Url { get; set; } = new();

		public List<string> Items { get; set; } = [];
	}

	sealed class ModeOptions
	{
		public ResourceKitMode Mode { get; set; }
	}

	sealed class UrlOptions
	{
		public bool UseDbGate { get; set; } = true;

		public ResourceKitUrl Https { get; set; } = new() { Endpoint = "https", DisplayText = "API" };
	}
}
