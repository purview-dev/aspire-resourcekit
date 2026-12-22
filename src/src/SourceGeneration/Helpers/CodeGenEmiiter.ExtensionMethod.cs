using Purview.Aspire.ResourceKit.SourceGeneration.Models;

namespace Purview.Aspire.ResourceKit.SourceGeneration.Helpers;

partial class CodeGenEmiiter
{
	static void EmitExtensionClass(OutputContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();

		context.Debug($"Generating extension class for host kit: {context.HostKit.HostKitType.Name}");

		using (context.Writer.BlockNamespaceScope(TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder))
		{
			AttributeDeclarationOptions editorBrowsable = new(
				TypeLibrary.System.ComponentModel.EditorBrowsableAttribute
			)
			{
				Arguments = [new(TypeLibrary.System.ComponentModel.EditorBrowsableState.StaticMember("Never"))],
			};

			context
				.Writer.XmlSummary($"Extension methods for {CodeWriter.XmlSee(context.HostKit.HostKitType)}.")
				.Class(
					new($"{context.HostKit.HostKitType.Name}BuilderExtensions", context.HostKit.Accessibility)
					{
						IsStatic = true,
						Attributes = [editorBrowsable],
					},
					body => BuildExtensionMethod(body, context)
				);
		}
	}

	static void BuildExtensionMethod(CodeWriter writer, OutputContext context)
	{
		writer.XmlSummary($"Adds and configures <see cref=\"{context.HostKit.HostKitType}\"/>.");
		writer
			.XmlParam(
				"builder",
				$"The <see cref=\"{TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder}\"/> to add the host kit to."
			)
			.XmlParam(
				"onBuilt",
				"<para>",
				$"An optional action to invoke after the host kit is built (post <see cref=\"{TypeLibrary.Purview.Aspire.ResourceKit.IHostKit}.Build({TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder})\"/>).",
				"</para>",
				"<para>",
				"Allows for additional customization/ additions to the host kit before it is configured.",
				"</para>"
			)
			.XmlParam(
				"onConfigured",
				$"An optional action to invoke after the host kit is configured (post <see cref=\"{TypeLibrary.Purview.Aspire.ResourceKit.IHostKit}.Configure\"/>)."
			);

		if (context.HostKit.ShouldGenerateOptions)
		{
			writer.XmlParam(
				"configureOptions",
				$"An optional action that provides access to the <see cref=\"{CodeWriter.XmlText(TypeLibrary.Microsoft.Extensions.Options.OptionsBuilder.MakeGeneric("TOptions"))}\"/> for additional configuration."
			);
		}

		writer.XmlReturn("The same builder instance for chaining.");

		List<ParameterDeclarationOptions> parameters =
		[
			new("builder", TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder) { IsThis = true },
			new(
				"onBuilt",
				TypeLibrary
					.System.Action.WithArity(2)
					.MakeGeneric(context.HostKit.HostKitType, TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder)
					.MakeNullable(writer)
			)
			{
				DefaultValue = "null",
			},
			new("onConfigured", TypeLibrary.System.Action.MakeGeneric(context.HostKit.HostKitType).MakeNullable(writer))
			{
				DefaultValue = "null",
			},
		];

		if (context.HostKit.ShouldGenerateOptions)
		{
			parameters.Add(
				new(
					"configureOptions",
					TypeLibrary
						.System.Action.MakeGeneric(
							TypeLibrary.Microsoft.Extensions.Options.OptionsBuilder.MakeGeneric(
								context.HostKit.OptionsType
							)
						)
						.MakeNullable(writer)
				)
				{
					DefaultValue = "null",
				}
			);
		}

		using (
			writer.MethodScope(
				new(
					context.HostKit.ExtensionMethodName,
					TypeLibrary.Aspire.Hosting.IDistributedApplicationBuilder,
					TypeDeclarationAccessibility.Public
				)
				{
					IsStatic = true,
					Parameters = [.. parameters],
				}
			)
		)
		{
			if (context.HostKit.ShouldGenerateOptions)
			{
				//writer
				//	.Comment("Bind the host kit options from configuration, or create a new instance if not found.")
				//	.Write($"var optionsBuilder = builder.Services.AddOptions<{context.HostKit.OptionsType}>")
				//	.WriteArgumentList([], terminate: false)
				//	.NewLine()
				//	.Indented(w =>
				//		w.WriteInvocationLine(".BindConfiguration", [$"{context.HostKit.OptionsType}.SectionName"])
				//	);

				writer
					.Comment("Bind the host kit options from configuration using the generated AOT-safe binder.")
					.Assignment("var", "optionsBuilder", assignment =>
						assignment.MethodCallChain(
							"builder.Services.AddOptions",
							[],
							chain =>
								chain.Method(
									"Configure",
									arguments:
									[
										$"(options, configuration) => options.Bind(configuration, {context.HostKit.OptionsType}.SectionName)",
									],
									genericArguments: [TypeLibrary.Microsoft.Extensions.Configuration.IConfiguration]
								),
							genericArguments: [context.HostKit.OptionsType]
						)
					);

				writer
					.NewLine()
					.MethodCallOn("configureOptions", "Invoke", ["optionsBuilder"], nullConditional: true)
					.MethodCallOn("optionsBuilder", "ValidateOnStart")
					.NewLine();

				writer
					.Assignment("var", "hostKitOptions", assignment => assignment.New(context.HostKit.OptionsType, []))
					.NewLine()
					.MethodCallOn(
						"hostKitOptions",
						"Bind",
						["builder.Configuration", $"{context.HostKit.OptionsType}.SectionName"]
					);
			}

			writer
				.Comment("Create an instance of the generated host kit and configure it.")
				.Assignment(context.HostKit.HostKitType, "hostKit", assignment =>
					assignment.New(
						context.HostKit.HostKitType,
						context.HostKit.ShouldGenerateOptions
							? ["onBuilt", "onConfigured", "hostKitOptions"]
							: ["onBuilt", "onConfigured"]
					)
				);

			writer
				.MethodCallOn("hostKit", "Build", ["builder"])
				.MethodCallOn("hostKit", "Configure")
				.MethodCallOn("builder.Services", "AddSingleton", ["hostKit"]);

			writer.Return("builder");
		}
	}
}
