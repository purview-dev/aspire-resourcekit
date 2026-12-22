using Purview.Aspire.ResourceKit.SourceGeneration.Models;

namespace Purview.Aspire.ResourceKit.SourceGeneration.Helpers;

#pragma warning disable PSGFR19, IDE0010

partial class CodeGenEmiiter
{
	static void EmitBindMethod(CodeWriter writer, Action<CodeWriter> writeBody, bool suppressReflectionFallback)
	{
		writer.NewLine();
		if (suppressReflectionFallback)
		{
			writer
				.Line(
					"[global::System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(\"Trimming\", \"IL2026\", Justification = \"A custom options property uses the configuration binder fallback; preserve its metadata for trimming.\")]"
				)
				.Line(
					"[global::System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage(\"Aot\", \"IL3050\", Justification = \"A custom options property uses the configuration binder fallback; preserve its metadata for AOT.\")]"
				);
		}

		using (
			writer.MethodScope(
				new("Bind", TypeDeclarationAccessibility.Internal)
				{
					Parameters =
					[
						new("configuration", TypeLibrary.Microsoft.Extensions.Configuration.IConfiguration),
						new("sectionPath", TypeLibrary.System.String),
					],
				}
			)
		)
		{
			writeBody(writer);
		}
	}

	static bool EmitOptionPropertyBindings(
		CodeWriter writer,
		string receiver,
		string sectionPathExpression,
		EquatableArray<OptionPropertyModel> properties
	)
	{
		var hasUnknown = false;
		foreach (var property in properties)
		{
			if (property.Kind == OptionBindingKind.Unknown)
				hasUnknown = true;

			EmitOptionPropertyBinding(writer, receiver, sectionPathExpression, property);
		}

		return hasUnknown;
	}

	static void EmitOptionPropertyBinding(
		CodeWriter writer,
		string receiver,
		string sectionPathExpression,
		OptionPropertyModel property
	) =>
		EmitOptionPropertyBinding(
			writer,
			receiver,
			sectionPathExpression,
			property.Name,
			property.Kind,
			property.TypeName,
			property.IsNullableValueType
		);

	static void EmitOptionPropertyBinding(
		CodeWriter writer,
		string receiver,
		string sectionPathExpression,
		string propertyName,
		OptionBindingKind kind,
		string typeName,
		bool nullableValueType,
		string variablePrefix = ""
	)
	{
		var target = $"{receiver}.{propertyName}";
		var key = $"{sectionPathExpression} + \":{propertyName}\"";
		var raw = $"raw{variablePrefix}{propertyName}";
		var parsed = $"parsed{variablePrefix}{propertyName}";

		switch (kind)
		{
			case OptionBindingKind.String:
				writer.Line($"if (configuration[{key}] is {{ }} {raw}) {target} = {raw};");
				return;

			case OptionBindingKind.Enum:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseEnum<{typeName}>({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseEnum<{typeName}>({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Boolean:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseBoolean({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseBoolean({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Int32:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseInt32({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseInt32({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Int64:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseInt64({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseInt64({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Double:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDouble({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDouble({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Decimal:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDecimal({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDecimal({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Guid:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseGuid({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseGuid({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.DateTime:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDateTime({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDateTime({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.DateTimeOffset:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDateTimeOffset({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseDateTimeOffset({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.TimeSpan:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseTimeSpan({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseTimeSpan({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Uri:
				EmitParsedBinding(
					writer,
					target,
					key,
					nullableValueType,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseUri({{0}}, out var {parsed})",
					parsed,
					$"global::Purview.Aspire.ResourceKit.ResourceKitOptionsBinding.TryParseUri({raw}, out var {parsed})"
				);
				return;

			case OptionBindingKind.Unknown:
				writer.Line($"var {raw}Section = configuration.GetSection({key});");
				writer.Line($"if ({raw}Section.Exists()) {target} = {raw}Section.Get<{typeName}>()!;");
				return;
		}
	}

	static void EmitParsedBinding(
		CodeWriter writer,
		string target,
		string key,
		bool nullableValueType,
		string directTryParse,
		string parsedVariable,
		string rawTryParse
	)
	{
		if (!nullableValueType)
		{
			writer.Line(
				$"if ({string.Format(System.Globalization.CultureInfo.InvariantCulture, directTryParse, $"configuration[{key}]")}) {target} = {parsedVariable};"
			);
			return;
		}

		var raw = $"raw{parsedVariable.Substring("parsed".Length)}";
		writer.Line($"var {raw} = configuration[{key}];");
		using (writer.IfBlockScope($"{raw} is not null"))
		{
			using (writer.IfBlockScope($"{raw}.Length == 0"))
				writer.Line($"{target} = null;");
			using (writer.ElseIfScope(rawTryParse))
				writer.Line($"{target} = {parsedVariable};");
		}
	}
}
