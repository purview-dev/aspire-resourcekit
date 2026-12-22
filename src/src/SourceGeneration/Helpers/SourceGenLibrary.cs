using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Purview.Aspire.ResourceKit.SourceGeneration.Models;

namespace Purview.Aspire.ResourceKit.SourceGeneration.Helpers;

static class SourceGenLibrary
{
	// The aggregate generation model (value-equatable) and the per-compilation execution context,
	// kept separate so the context never participates in incremental output caching.
	internal sealed record GeneratorPipelines(
		IncrementalValueProvider<KitGenerationModel> Outputs,
		IncrementalValueProvider<GenerationContext<KitGenerationCapabilities>> Context
	);

	public static GeneratorPipelines GetGeneratorValueProviders(IncrementalGeneratorInitializationContext context)
	{
		var generationContext = IncrementalPipeline.GenerationContextValueProvider<
			KitGenerationCapabilities,
			HostKitGenerator
		>(
			context,
			static (compilation, generatorName, logger, _) =>
			{
				var hasIServivceCollection = TypeHelpers.HasType(
					compilation,
					TypeLibrary.Microsoft.Extensions.DependencyInjection.IServiceCollection
				);
				var hasConfigurationBinder = TypeHelpers.HasType(
					compilation,
					TypeLibrary.Microsoft.Extensions.Configuration.ConfigurationBinder
				);

				return new(hasIServivceCollection, hasConfigurationBinder);
			},
			PropertyLibrary.DisablePurviewAspireResourceKitSourceGeneratorPropertyName
		);
		var hostKits = GetHostKitPipeline(context);
		var resourceDefinitions = GetResourceDefinitionPipeline(context);
		var genericResourceDefinitions = GetGenerationResourceDefinitionPipeline(context);
		var allResourceKits = GetCombineResourceDefinitionsPipeline(resourceDefinitions, genericResourceDefinitions);
		var resourceGroups = GetResourceGroupPipeline(
				context,
				TypeLibrary.Purview.Aspire.ResourceKit.ResourceGroupAttribute,
				GeneratorTrackingNames.ResourceGroupTargets
			)
			.CollectWith(
				GetResourceGroupPipeline(
					context,
					TypeLibrary.Purview.Aspire.ResourceKit.GenericResourceGroupAttribute,
					GeneratorTrackingNames.GenericResourceGroupTargets
				),
				static (groups, genericGroups, _) =>
					EquatableArray<GeneratorResult<ResourceGroupModel>>.Create([
						.. groups
							.Concat(genericGroups)
							.Where(static g => !g.IsEmpty)
							// A class carrying both attributes arrives from both pipelines; SG0029 blocks it, so
							// keep one model per type and let the diagnostic speak.
							.GroupBy(static g => g.Value.GroupType.MetadataFullName, StringComparer.Ordinal)
							.Select(static g => g.First())
							// Order by type so the aggregate is deterministic whatever order the groups arrive in.
							.OrderBy(static g => g.Value.GroupType.MetadataFullName, StringComparer.Ordinal),
					]),
				GeneratorTrackingNames.CombineResourceGroups
			);

		var provider = generationContext
			.CollectWith(
				hostKits,
				static (_, hostKits, _) => new KitGenerationModel(hostKits, []) { HostKit = hostKits.FirstOrDefault() },
				GeneratorTrackingNames.CollectHostKits
			)
			.CombineWith(
				allResourceKits,
				CombineResourceDefinitionsPipeline(),
				GeneratorTrackingNames.CollectResourceKits
			)
			.CombineWith(
				resourceGroups,
				static (model, groups, _) =>
					model with
					{
						ResourceGroups = groups,
						// Evaluated here because only the pair decides whether a group can be emitted, and only
						// now are the host kit and its groups both known.
						HierarchyDiagnostics = WithGroupAccessibilityDiagnostics(model, groups),
					},
				GeneratorTrackingNames.CollectResourceGroups
			);

		return new(provider, generationContext);
	}

	static Func<
		KitGenerationModel,
		EquatableArray<GeneratorResult<ResourceKitModel>>,
		CancellationToken,
		KitGenerationModel
	> CombineResourceDefinitionsPipeline() =>
		static (outputContext, resourceKits, cancellationToken) =>
		{
			cancellationToken.ThrowIfCancellationRequested();

			var allKits = resourceKits
				.Where(static r => !r.IsEmpty)
				.OrderBy(static r => r.Value.ResourceKitType.MetadataFullName, StringComparer.Ordinal)
				.ToArray();

			var models = allKits.Select(static r => r.Value).ToImmutableArray();
			var hierarchyNodes = models
				.Select(static model => new ResourceKitRules.HierarchyNode(
					model.ResourceKitType,
					model.ParentType,
					model.ResourceKitType.Name,
					model.PropertyName
				))
				.ToImmutableArray();

			var hierarchyDiagnostics = ResourceKitRules
				.EvaluateHierarchy(hierarchyNodes)
				.Select(finding => ToHierarchyDiagnostic(finding, models))
				.Concat(EvaluateChildGroupDiagnostics(models))
				.ToImmutableArray();

			var groupedResourceKits = allKits
				.GroupBy(static r =>
				{
					if (r.Value.ResourceKitType.IsGlobalNamespace)
						return "<<global-namespace>>";

					// Use the namespace of the target type as the key for grouping
					return r.Value.ResourceKitType.Namespace!;
				})
				.OrderBy(static g => g.Key, StringComparer.Ordinal)
				.Select(static g => new ResourceKitGroup(
					g.Key,
					EquatableArray<GeneratorResult<ResourceKitModel>>.Create([.. g])
				))
				.ToArray();

			var order = ResourceKitHierarchyOrdering.ParentsFirst(
				allKits.Where(static r => r.ShouldProcess).Select(static r => r.Value),
				cancellationToken
			);

			return outputContext with
			{
				ResourceKits = EquatableArray<ResourceKitGroup>.Create(groupedResourceKits),
				HierarchyDiagnostics = EquatableArray<ReportableDiagnostic>.Create([.. hierarchyDiagnostics]),
				HierarchyOrder = order,
			};
		};

	static ReportableDiagnostic ToHierarchyDiagnostic(
		ResourceKitRules.HierarchyFinding finding,
		ImmutableArray<ResourceKitModel> models
	)
	{
		var model = models[finding.NodeIndex];
		var location = model.Location.IsEmpty ? Location.None : model.Location.ToLocation();

		return ReportableDiagnostic.Create(finding.Descriptor, isBlocking: true, location, [.. finding.MessageArgs]);
	}

	/// <summary>
	/// Appends the accessibility rules that compare each resource group with the host kit it is emitted
	/// beside, keeping the hierarchy diagnostics already gathered.
	/// </summary>
	/// <remarks>
	/// A nested group is SG0045's case and has no single accessibility to compare, so it is skipped here.
	/// </remarks>
	static EquatableArray<ReportableDiagnostic> WithGroupAccessibilityDiagnostics(
		KitGenerationModel model,
		EquatableArray<GeneratorResult<ResourceGroupModel>> groups
	)
	{
		if (model.HostKit.IsEmpty || groups.IsEmpty)
			return model.HierarchyDiagnostics;

		var hostKit = model.HostKit.Value;
		List<ReportableDiagnostic> diagnostics = [.. model.HierarchyDiagnostics];
		foreach (var group in groups)
		{
			var groupModel = group.Value;
			if (
				groupModel.GroupType.IsNested
				|| ResourceKitRules.EvaluateGroupHostKitAccessibility(
					groupModel.Accessibility,
					hostKit.Accessibility,
					groupModel.Name,
					hostKit.HostKitType.Name,
					groupModel.Location.IsEmpty ? Location.None : groupModel.Location.ToLocation()
				)
					is not { } rule
			)
			{
				continue;
			}

			diagnostics.Add(rule.ToDiagnosticInfo());
		}

		return EquatableArray<ReportableDiagnostic>.Create([.. diagnostics]);
	}

	// A warning, not an error: an explicit child group is allowed, but it silently changes visual placement.
	// A child with no [InGroup] inherits the parent's primary group and never reaches this check.
	static ImmutableArray<ReportableDiagnostic> EvaluateChildGroupDiagnostics(ImmutableArray<ResourceKitModel> models)
	{
		var byType = models
			.GroupBy(static model => model.ResourceKitType.MetadataFullName, StringComparer.Ordinal)
			.ToDictionary(static group => group.Key, static group => group.First(), StringComparer.Ordinal);

		List<ReportableDiagnostic> diagnostics = [];
		foreach (var child in models)
		{
			if (!child.HasParent || child.Groups.IsEmpty)
				continue;

			if (!byType.TryGetValue(child.ParentType.MetadataFullName, out var parent) || parent.Groups.IsEmpty)
				continue;

			var childGroup = child.Groups[0];
			var parentGroup = parent.Groups[0];
			if (childGroup == parentGroup)
				continue;

			diagnostics.Add(
				ReportableDiagnostic.Create(
					DiagnosticLibrary.ResourceKitChildGroupDiffersFromParent,
					isBlocking: false,
					child.Location.IsEmpty ? Location.None : child.Location.ToLocation(),
					child.ResourceKitType.Name,
					childGroup.Name,
					parent.ResourceKitType.Name,
					parentGroup.Name
				)
			);
		}

		return [.. diagnostics];
	}

	static IncrementalValueProvider<
		EquatableArray<GeneratorResult<ResourceKitModel>>
	> GetCombineResourceDefinitionsPipeline(
		IncrementalValuesProvider<GeneratorResult<ResourceKitModel>> resourceDefinitions,
		IncrementalValuesProvider<GeneratorResult<ResourceKitModel>> genericResourceDefinitions
	) =>
		resourceDefinitions.CollectWith(
			genericResourceDefinitions,
			static (resourceKits, genericResourceKits, _) =>
				EquatableArray<GeneratorResult<ResourceKitModel>>.Create([.. resourceKits, .. genericResourceKits]),
			GeneratorTrackingNames.CombineResourceKits
		);

	static IncrementalValuesProvider<GeneratorResult<ResourceKitModel>> GetGenerationResourceDefinitionPipeline(
		IncrementalGeneratorInitializationContext context
	) =>
		IncrementalPipeline.ForAttributeWithMetadataName(
			context,
			TypeLibrary.Purview.Aspire.ResourceKit.GenericResourceDefinitionAttribute,
			transform: static (ctx, ct) => GetResourceKitModel(ctx, ct),
			predicate: static (s, _) => s is ClassDeclarationSyntax,
			trackingName: GeneratorTrackingNames.GenericResourceDefinitionTargets
		);

	static IncrementalValuesProvider<GeneratorResult<ResourceKitModel>> GetResourceDefinitionPipeline(
		IncrementalGeneratorInitializationContext context
	) =>
		IncrementalPipeline.ForAttributeWithMetadataName(
			context,
			TypeLibrary.Purview.Aspire.ResourceKit.ResourceDefinitionAttribute,
			transform: static (ctx, ct) => GetResourceKitModel(ctx, ct),
			predicate: static (s, _) => s is ClassDeclarationSyntax,
			trackingName: GeneratorTrackingNames.ResourceDefinitionTargets
		);

	static IncrementalValuesProvider<GeneratorResult<ResourceGroupModel>> GetResourceGroupPipeline(
		IncrementalGeneratorInitializationContext context,
		TypeIdentity attribute,
		string trackingName
	) =>
		IncrementalPipeline.ForAttributeWithMetadataName(
			context,
			attribute,
			transform: static (ctx, ct) => GetResourceGroupModel(ctx, ct),
			predicate: static (s, _) => s is ClassDeclarationSyntax,
			trackingName: trackingName
		);

	static IncrementalValuesProvider<GeneratorResult<HostKitModel>> GetHostKitPipeline(
		IncrementalGeneratorInitializationContext context
	) =>
		// Get all classes decorated with the HostKitAttribute, ResourceDefinitionAttribute, or GenericResourceDefinitionAttribute
		IncrementalPipeline.ForAttributeWithMetadataName(
			context,
			TypeLibrary.Purview.Aspire.ResourceKit.HostKitAttribute,
			transform: static (ctx, ct) => GetHostKitModel(ctx, ct),
			predicate: static (s, _) => s is ClassDeclarationSyntax,
			trackingName: GeneratorTrackingNames.HostKitTargets
		);

	static GeneratorResult<HostKitModel> GetHostKitModel(
		GeneratorAttributeSyntaxContext context,
		CancellationToken cancellationToken
	)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var symbol = (INamedTypeSymbol)context.TargetSymbol;

		var data = HostKitAttributeData.FromAttributeData(context.Attributes);
		TypeIdentity hostKitType = new(symbol);
		var optionsType = data.GenerateOptions
			? hostKitType.Nested(hostKitType.Name + TypeLibraryGenerator.OptionsBaseClassSuffix)
			: TypeIdentity.Empty;

		var diagnostics = ResourceKitRules
			.EvaluateHostKit(symbol, cancellationToken)
			.Select(static rule => rule.ToDiagnosticInfo())
			.ToImmutableArray();

		return GeneratorResult<HostKitModel>.Create(
			new(
				HostKitType: hostKitType,
				OptionsType: optionsType,
				ResourceKitBaseType: TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase,
				Accessibility: symbol.DeclaredAccessibility.ToTypeDeclarationAccessibility(),
				ExtensionMethodName: data.ExtensionMethodName ?? PropertyLibrary.DefaultExtensionMethodName,
				Mode: data.Mode,
				CustomOptions: data.GenerateOptions
					? ResourceKitRules.GetCustomOptionProperties(
						symbol,
						symbol.Name + TypeLibraryGenerator.OptionsBaseClassSuffix
					)
					: EquatableArray<OptionPropertyModel>.Empty
			),
			diagnostics
		);
	}

	static GeneratorResult<ResourceKitModel> GetResourceKitModel(
		GeneratorAttributeSyntaxContext context,
		CancellationToken cancellationToken
	)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var symbol = (INamedTypeSymbol)context.TargetSymbol;
		var allAttributes = ResourceDefinitionAttributeData.AllAttributeData(symbol.GetAttributes()).ToArray();
		var matchedAttribute = allAttributes.FirstOrDefault();

		var resourceName = matchedAttribute.Instance.Name ?? symbol.Name.TrimSuffix(TypeLibraryGenerator.TrimSuffixes);
		var hasExplicitBaseType = TypeHelpers.HasExplicitBaseType(symbol);
		var isGenericResourceDefinition = matchedAttribute.Attribute.AttributeClass!.IsGenericType;
		var propertyName = matchedAttribute.Instance.PropertyName
			?? symbol.Name.TrimSuffix(TypeLibraryGenerator.TrimSuffixes)!;
		var (aspireResourceType, _) = ResourceKitRules.ResolveResourceType(matchedAttribute, symbol);
		var parent = ResourceKitRules.GetParent(symbol);
		var generatedBuildResource = ResourceKitRules.GetGeneratedBuildResource(symbol, matchedAttribute);

		TypeIdentity resourceKitType = new(symbol);
		var optionsType = resourceKitType.Nested(symbol.Name + TypeLibraryGenerator.OptionsBaseClassSuffix);

		var diagnostics = ResourceKitRules
			.EvaluateResourceKit(symbol, context.SemanticModel.Compilation, cancellationToken)
			.Concat(
				ResourceKitRules.EvaluateGeneratedMemberCollisions(symbol, propertyName, resourceName ?? symbol.Name)
			)
			.Select(static rule => rule.ToDiagnosticInfo())
			.ToImmutableArray();

		return GeneratorResult<ResourceKitModel>.Create(
			new(
				ResourceKitType: resourceKitType,
				OptionsType: optionsType,
				AspireResourceType: aspireResourceType,
				ParentType: parent is null ? TypeIdentity.Empty : new(parent),
				Accessibility: symbol.DeclaredAccessibility.ToTypeDeclarationAccessibility(),
				PropertyName: propertyName,
				ResourceName: resourceName ?? "<unknown>",
				HasExplicitBaseType: hasExplicitBaseType,
				Mode: matchedAttribute.Instance.Mode,
				Groups: EquatableArray<TypeIdentity>.Create([
					.. ResourceKitRules.GetGroups(symbol).Select(static g => new TypeIdentity(g)),
				]),
				Urls: GetUrlModels(symbol),
				GeneratedBuildResourceMethod: generatedBuildResource is { } method
					? $"{method.ExtensionsType}.{method.MethodName}"
					: null,
				GeneratedBuildResourcePath: generatedBuildResource?.Path,
				GeneratedBuildResourceScript: generatedBuildResource?.Script,
				CustomOptions: ResourceKitRules.GetCustomOptionProperties(
					symbol,
					symbol.Name + TypeLibraryGenerator.OptionsBaseClassSuffix
				),
				Location: SourceLocationModel.From(
					symbol.Locations.FirstOrDefault(static location => location.IsInSource)
				)
			),
			diagnostics
		);
	}

	static GeneratorResult<ResourceGroupModel> GetResourceGroupModel(
		GeneratorAttributeSyntaxContext context,
		CancellationToken cancellationToken
	)
	{
		cancellationToken.ThrowIfCancellationRequested();

		var symbol = (INamedTypeSymbol)context.TargetSymbol;
		var data = ResourceGroupAttributeData.FromAttributeData(context.Attributes);
		var parent = ResourceKitRules.GetGroupParent(symbol);

		TypeIdentity groupType = new(symbol);

		var diagnostics = ResourceKitRules
			.EvaluateResourceGroup(symbol, cancellationToken)
			.Select(static rule => rule.ToDiagnosticInfo())
			.ToImmutableArray();

		return GeneratorResult<ResourceGroupModel>.Create(
			new(
				GroupType: groupType,
				OptionsType: groupType.Nested(symbol.Name + TypeLibraryGenerator.OptionsBaseClassSuffix),
				ParentType: parent is null ? TypeIdentity.Empty : new(parent),
				Accessibility: symbol.DeclaredAccessibility.ToTypeDeclarationAccessibility(),
				Name: ResourceKitRules.GroupName(symbol),
				PropertyName: ResourceKitRules.GroupPropertyName(symbol),
				ShowInDashboard: data.ShowInDashboard,
				Mode: data.Mode,
				Urls: GetUrlModels(symbol),
				CustomOptions: ResourceKitRules.GetCustomOptionProperties(
					symbol,
					symbol.Name + TypeLibraryGenerator.OptionsBaseClassSuffix
				),
				Location: SourceLocationModel.From(
					ResourceKitRules.GetGroupDeclarationLocation(symbol, cancellationToken)
				)
			),
			diagnostics
		);
	}

	static EquatableArray<UrlModel> GetUrlModels(INamedTypeSymbol symbol) =>
		EquatableArray<UrlModel>.Create([.. ResourceKitRules.GetUrls(symbol).Select(static u => u.Model)]);
}
