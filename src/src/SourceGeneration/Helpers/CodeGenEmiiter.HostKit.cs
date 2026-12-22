using System.Collections.Immutable;
using Purview.Aspire.ResourceKit.SourceGeneration.Models;

namespace Purview.Aspire.ResourceKit.SourceGeneration.Helpers;

partial class CodeGenEmiiter
{
	static void EmitHostKit(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Info($"Generating {context.HostKit.HostKitType.MetadataFullName}...");

		using var nsScope = context.Writer.BlockNamespaceScope(context.HostKit.HostKitType);

		var primaryConstructorParameters = ImmutableArray.CreateBuilder<ParameterDeclarationOptions>();
		primaryConstructorParameters.Add(
			new(
				"onBuilt",
				TypeLibrary
					.System.Action.WithArity(2)
					.MakeGeneric(context.HostKit.HostKitType, TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder)
					.MakeNullable(context.Writer)
			)
		);
		primaryConstructorParameters.Add(
			new(
				"onConfigured",
				TypeLibrary.System.Action.MakeGeneric(context.HostKit.HostKitType).MakeNullable(context.Writer)
			)
		);

		if (context.HostKit.ShouldGenerateOptions)
			primaryConstructorParameters.Add(new("options", context.HostKit.OptionsType.MakeNullable(context.Writer)));

		using (
			context
				.Writer.XmlSummary("Represents the generated Host Kit and composes all discovered Resources Kits")
				.ClassScope(
					new(context.HostKit.HostKitType, context.HostKit.Accessibility)
					{
						IsPartial = true,
						BaseType = TypeLibrary.Purview.Aspire.ResourceKit.HostKitBase.MakeGeneric(
							context.HostKit.HostKitType
						),
						PrimaryConstructorParameters = primaryConstructorParameters.ToImmutable(),
						ConstructorParametersOnSeparateLines = true,
					}
				)
		)
		{
			// Write the Options property if the host kit has options
			if (context.HostKit.ShouldGenerateOptions)
			{
				context
					.Writer.XmlSummary($"Gets the Host Kit options <see cref=\"{context.HostKit.OptionsType}\"/>.")
					.Property(
						new("Options", context.HostKit.OptionsType, TypeDeclarationAccessibility.Public)
						{
							HasGetter = true,
							IsInitOnly = true,
							Initializer = "options",
						}
					);
			}

			// Surface the execution mode from the bound options (or the attribute) so the base class gates Build.
			ModeOverride(
				context.Writer,
				context.HostKit.ShouldGenerateOptions ? "Options.Mode" : ModeExpression(context.HostKit.Mode)
			);

			if (context.HostKit.ShouldGenerateOptions)
			{
				context
					.Writer.NewLine()
					.XmlInheritDoc()
					.Property(
						new(
							"ModeOverride",
							TypeLibrary.System.Nullable.MakeGeneric(
								TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode
							),
							TypeDeclarationAccessibility.Protected
						)
						{
							IsOverride = true,
							ExpressionBody = "Options.ModeOverride",
						}
					);
			}

			// Write the typed resource group accessor
			if (context.HasResourceGroups)
				GenerateGroupsProperty(context);

			// Write the Resource Kit properties
			if (context.Model.HasResourceKits)
			{
				GenerateResourceKitProperties(context, cancellationToken);
			}
			else
			{
				context.Writer.Comment(
					"Note: No resources were discovered for this host kit. The Resources property will be an empty list."
				);
			}

			// Write the Build method
			GenerateBuildMethod(context, cancellationToken);

			// Write the Configure method
			GenerateConfigureMethod(context, cancellationToken);

			// Write the partial lifecycle hooks.
			GenerateLifecyclePartialMethods(context, cancellationToken);

			if (context.HasResourceGroups)
				GenerateGroupsClass(context, cancellationToken);

			if (context.Model.HostKit.Value.ShouldGenerateOptions)
			{
				// Generate the options class.
				GenerateHostKitOptionsClass(context, cancellationToken);
			}
		}
	}

	static void EmitResourceKitBase(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Debug(
			$"Generating Resource Kit base class for host kit: {context.Model.HostKit.Value.HostKitType.Name}"
		);

		using (context.Writer.BlockNamespaceScope(context.Model.HostKit.Value.ResourceKitBaseType.Namespace))
		{
			context
				.Writer.XmlSummary("Represents a typed base class for all generated Resource Kits for the Host Kit.")
				.Class(
					new(context.Model.HostKit.Value.ResourceKitBaseType.Name, context.Model.HostKit.Value.Accessibility)
					{
						IsPartial = true,
						IsAbstract = true,
						BaseType = TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitBase.MakeGeneric(
							context.Model.HostKit.Value.HostKitType,
							"TResource"
						),
						GenericTypes =
						[
							new("TResource")
							{
								Constraints =
								[
									.. new[] { $"class, {TypeLibrary.Aspire.Hosting.ApplicationModel.IResource}" },
								],
							},
						],
					},
					body =>
						body.XmlSummary("Initializes a new instance of the Host Kit Resource Kit base class.")
							.Constructor(
								new(
									context.Model.HostKit.Value.ResourceKitBaseType,
									TypeDeclarationAccessibility.Protected
								)
								{
									Parameters =
									[
										new("hostKit", context.Model.HostKit.Value.HostKitType),
										new("name", TypeLibrary.System.String.MakeNullable(context.Writer)),
									],
									Initializer = $"base(hostKit, name)",
								},
								body => body.Comment("Empty")
							)
				);
		}
	}

	static void GenerateGroupsProperty(OutputContext context)
	{
		var groupsType = context.HostKit.HostKitType.Nested(GroupsClassName);

		context
			.Writer.XmlSummary("Gets the resource groups composed by this host kit.")
			.XmlException(
				TypeLibrary.System.InvalidOperationException,
				"Thrown if the groups have not been initialized. Call Build first."
			);

		context.Writer.Property(
			new("Groups", groupsType, TypeDeclarationAccessibility.Public)
			{
				HasGetter = true,
				HasSetter = true,
				SetterAccessibility = TypeDeclarationAccessibility.Private,
			},
			writeGetterBody =>
				writeGetterBody.Return(
					$"field ?? throw new {TypeLibrary.System.InvalidOperationException}({"The resource groups have not been initialized. Call Build first.".StringLiteral()})"
				),
			writeSetterBody => writeSetterBody.Assignment("field", "value")
		);
	}

	static void GenerateResourceKitProperties(OutputContext context, CancellationToken cancellationToken)
	{
		context.Debug(
			$"Processing {context.ResourceKitCount} resource kits for {context.HostKit.HostKitType.MetadataFullName}...",
			1
		);

		foreach (var resourceKit in context.HierarchyOrder.AsImmutableArray().Where(static kit => !kit.HasParent))
		{
			cancellationToken.ThrowIfCancellationRequested();

			context.Debug($"Generating properties for resource kit: {resourceKit.ResourceKitType.Name}", 2);

			context
				.Writer.XmlSummary($"Gets the <see cref=\"{resourceKit.ResourceKitType}\" /> resource instance.")
				.XmlException(
					TypeLibrary.System.InvalidOperationException,
					"Thrown if the resource has not been initialized on get, or if the resource has already been initialized on set."
				)
				.XmlException(TypeLibrary.System.ArgumentNullException, "Thrown if the resource is set to null.");

			context.Writer.Property(
				new(
					resourceKit.PropertyName,
					resourceKit.ResourceKitType,
					LeastAccessible(context.HostKit.Accessibility, resourceKit.Accessibility)
				)
				{
					HasGetter = true,
					HasSetter = true,
					SetterAccessibility = TypeDeclarationAccessibility.Private,
				},
				writeGetterBody =>
				{
					var message =
						$"The '{resourceKit.PropertyName}' resource has not been initialized. Call Build first.";
					writeGetterBody.Return(
						$"field ?? throw new {TypeLibrary.System.InvalidOperationException}({message.StringLiteral()})"
					);
				},
				writeSetterBody =>
				{
					writeSetterBody
						.MethodCallOn(TypeLibrary.System.ArgumentNullException, "ThrowIfNull", ["value"])
						.NewLine();

					using (writeSetterBody.IfBlockScope("field is not null"))
						writeSetterBody.Throw(
							TypeLibrary.System.InvalidOperationException,
							$"The '{resourceKit.PropertyName}' resource has already been initialized."
						);

					writeSetterBody.NewLine().Assignment("field", "value");
				}
			);
		}
	}

	static void GenerateBuildMethod(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Debug($"Generating Build method for host kit: {context.HostKit.HostKitType.Name}");

		context.Writer.XmlInheritDoc();
		using (
			context.Writer.MethodScope(
				new("Build", TypeDeclarationAccessibility.Public)
				{
					IsOverride = true,
					Parameters = [new("builder", TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder)],
				}
			)
		)
		{
			context
				.Writer.MethodCallOn(TypeLibrary.System.ArgumentNullException, "ThrowIfNull", ["builder"])
				.NewLine()
				.MethodCall("OnPreBuild", ["builder"])
				.NewLine();

			if (context.HasResourceGroups)
			{
				context
					.Writer.Comment("Creating the resource groups, parents before their children.")
					.Assignment(
						"Groups",
						new ObjectCreationOptions(context.HostKit.ShouldGenerateOptions ? ["Options"] : [])
					)
					.NewLine();
			}

			foreach (var resourceKit in context.HierarchyOrder)
			{
				cancellationToken.ThrowIfCancellationRequested();

				context.Writer.Comment($"Creating {resourceKit.ResourceKitType.Name} Resource Kit.");

				List<string> arguments = ["this"];
				if (context.ParentOf(resourceKit) is { } parent)
					arguments.Add(context.AccessPathOf(parent));

				arguments.Add(
					context.HostKit.ShouldGenerateOptions
						? context.OptionsPathOf(resourceKit)
						: resourceKit.ResourceName.StringLiteral()
				);

				context.Writer.Assignment(context.AccessPathOf(resourceKit), new ObjectCreationOptions([.. arguments]));

				context.Writer.NewLine();
			}

			if (!context.Model.HasResourceKits)
				context.Writer.Comment("No resource definitions were discovered for this host app.");
			else
			{
				context.Writer.Comment("Register the discovered app resources with the base class.");
				foreach (var resourceKit in context.HierarchyOrder)
				{
					cancellationToken.ThrowIfCancellationRequested();

					// The primary group is first; it decides where the kit is shown in the dashboard.
					string[] arguments =
					[
						context.AccessPathOf(resourceKit),
						.. resourceKit
							.Groups.AsImmutableArray()
							.Where(g => context.ResourceGroups.AsImmutableArray().Any(m => m.GroupType == g))
							.Select(g => $"Groups.{PropertyNameOf(context, g)}"),
					];
					context.Writer.MethodCall("AddResource", arguments);
				}
			}

			context
				.Writer.NewLine()
				.Comment(
					"Now that we've populated all of the resources, call the base classes",
					"Build method to register the app resources with the builder."
				)
				.MethodCallOn("base", "Build", ["builder"])
				.NewLine()
				.MethodCall("OnPostBuild", ["builder"])
				.NewLine()
				.Comment("Now the additional post-build func builder")
				.MethodCallOn("onBuilt", "Invoke", ["this", "builder"], nullConditional: true);
		}
	}

	static void GenerateConfigureMethod(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Debug($"Generating Configure method for host kit: {context.HostKit.HostKitType.Name}");

		context.Writer.XmlInheritDoc();
		using (context.Writer.MethodScope(new("Configure", TypeDeclarationAccessibility.Public) { IsOverride = true }))
		{
			context
				.Writer.NewLine()
				.MethodCall("OnPreConfigure")
				.NewLine()
				.Comment("Call the base classes Configure method first...")
				.MethodCallOn("base", "Configure", [], nullConditional: false)
				.NewLine()
				.MethodCall("OnPostConfigure")
				.NewLine();

			context
				.Writer.Comment("Now the additional post-configure func builder")
				.MethodCallOn("onConfigured", "Invoke", ["this"], nullConditional: true);
		}
	}

	static void GenerateLifecyclePartialMethods(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Debug($"Generating lifecycle partial methods for host kit: {context.HostKit.HostKitType.Name}");

		context
			.Writer.NewLine()
			.XmlSummary("Invoked before the host kit builds its resources.")
			.XmlParam("builder", ["The distributed application builder."])
			.PartialMethod(
				new("OnPreBuild")
				{
					Parameters = [new("builder", TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder)],
				}
			);

		context
			.Writer.NewLine()
			.XmlSummary("Invoked after the host kit builds and registers its resources.")
			.XmlParam("builder", ["The distributed application builder."])
			.PartialMethod(
				new("OnPostBuild")
				{
					Parameters = [new("builder", TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder)],
				}
			);

		context
			.Writer.NewLine()
			.XmlSummary("Invoked before the host kit configures its resources.")
			.PartialMethod(new("OnPreConfigure"));

		context
			.Writer.NewLine()
			.XmlSummary("Invoked after the host kit configures its resources.")
			.PartialMethod(new("OnPostConfigure"));
	}

	static void GenerateHostKitOptionsClass(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Debug($"Generating Host Kit Options class: {context.HostKit.OptionsType.Name}");

		context.Writer.NewLine().XmlSummary($"Typed settings for ${CodeWriter.XmlSee(context.HostKit.OptionsType)}.");

		using (
			context.Writer.ClassScope(
				new(context.HostKit.OptionsType.Name, TypeDeclarationAccessibility.Public)
				{
					IsSealed = true,
					IsPartial = true,
				}
			)
		)
		{
			context
				.Writer.XmlSummary("Configuration section name for host kit options.")
				.Field(
					new("SectionName", TypeLibrary.System.String, TypeDeclarationAccessibility.Public)
					{
						IsConst = true,
						Initializer = GeneratedText.QuoteLiteral(context.HostKit.HostKitType.Name),
					}
				);

			context
				.Writer.NewLine()
				.XmlSummary(
					"Gets or sets the execution mode in which this host kit and all of its resources participate."
				)
				.Property(
					new(
						"Mode",
						TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode,
						TypeDeclarationAccessibility.Public
					)
					{
						HasSetter = true,
						Initializer = ModeExpression(context.HostKit.Mode),
					}
				);

			context
				.Writer.NewLine()
				.XmlSummary(
					"Gets or sets an optional mode that replaces the configured mode of this host kit, every resource kit it composes and every resource group.",
					"When set, the value is used instead of each host, kit and group mode during evaluation; intended primarily for tests."
				)
				.Property(
					new(
						"ModeOverride",
						TypeLibrary.System.Nullable.MakeGeneric(TypeLibrary.Purview.Aspire.ResourceKit.ResourceKitMode),
						TypeDeclarationAccessibility.Public
					)
					{
						HasSetter = true,
					}
				);

			if (context.HasResourceGroups)
			{
				context
					.Writer.NewLine()
					.XmlSummary("Gets or sets options for the resource groups, one property per group.")
					.Property(
						new(
							"Groups",
							context.HostKit.OptionsType.Nested(GroupsOptionsClassName),
							TypeDeclarationAccessibility.Public
						)
						{
							HasGetter = true,
							IsInitOnly = true,
							Initializer = "new()",
						}
					);

				GenerateGroupsOptionsClass(context, cancellationToken);
			}

			if (context.HasResourceKits)
			{
				foreach (
					var resourceKit in context.HierarchyOrder.AsImmutableArray().Where(static kit => !kit.HasParent)
				)
				{
					cancellationToken.ThrowIfCancellationRequested();

					context
						.Writer.NewLine()
						.XmlSummary(
							$"Gets or sets options for {CodeWriter.XmlSee(resourceKit.ResourceKitType)}.",
							$"{CodeWriter.XmlSee(resourceKit.OptionsType)} for specific configuration options."
						)
						.Property(
							new(resourceKit.PropertyName, resourceKit.OptionsType, TypeDeclarationAccessibility.Public)
							{
								HasGetter = true,
								IsInitOnly = true,
								Initializer = "new()",
							}
						);
				}
			}

			EmitBindMethod(
				context.Writer,
				body =>
				{
					EmitOptionPropertyBinding(
						body,
						"this",
						"sectionPath",
						"Mode",
						OptionBindingKind.Enum,
						"global::Purview.Aspire.ResourceKit.ResourceKitMode",
						false
					);
					EmitOptionPropertyBinding(
						body,
						"this",
						"sectionPath",
						"ModeOverride",
						OptionBindingKind.Enum,
						"global::Purview.Aspire.ResourceKit.ResourceKitMode",
						true
					);
					if (context.HasResourceGroups)
						body.MethodCallOn("Groups", "Bind", ["configuration", "sectionPath + \":Groups\""]);

					foreach (
						var resourceKit in context.HierarchyOrder.AsImmutableArray().Where(static kit => !kit.HasParent)
					)
					{
						body.MethodCallOn(
							resourceKit.PropertyName,
							"Bind",
							["configuration", $"sectionPath + \":{resourceKit.PropertyName}\""]
						);
					}

					EmitOptionPropertyBindings(body, "this", "sectionPath", context.HostKit.CustomOptions);
				},
				suppressReflectionFallback: context
					.HostKit.CustomOptions.AsImmutableArray()
					.Any(static property => property.Kind == OptionBindingKind.Unknown)
			);
		}
	}
}
