using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;

namespace Purview.Aspire.ResourceKit;

static class OptionsEnvironmentHelper
{
	[RequiresUnreferencedCode(
		"OptionsHelper.Environment inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	internal static IReadOnlyDictionary<string, string> BuildEnvironmentVariables<TOptions>(
		TOptions options,
		string? sectionNameOverride = null,
		IEnumerable<Action<TOptions>>? overrides = null,
		IEnumerable<string>? ignorePaths = null
	)
	{
		ArgumentNullException.ThrowIfNull(options);

		var sectionName = string.IsNullOrWhiteSpace(sectionNameOverride)
			? OptionsHelper.SectionNameFor<TOptions>()
			: sectionNameOverride;

		Dictionary<string, string> values = [];
		foreach (var entry in OptionsInstanceFlattener.Flatten(options))
			values[ToEnvironmentKey(Combine(sectionName, entry.Path))] = entry.Value;

		if (overrides is not null)
		{
			foreach (var assignment in overrides)
			{
				ArgumentNullException.ThrowIfNull(assignment);
				var overrideValues = OptionsHelper.Assign(sectionName, assignment).AsEnvironmentVariables().Build();
				foreach (var (key, value) in overrideValues)
					values[key] = value;
			}
		}

		if (ignorePaths is not null)
		{
			foreach (var memberPath in ignorePaths)
			{
				ArgumentException.ThrowIfNullOrWhiteSpace(memberPath);
				var path = $"{sectionName}__{memberPath.Replace(".", "__", StringComparison.Ordinal)}";
				RemovePath(values, path);
			}
		}

		return values;
	}

	static void RemovePath(Dictionary<string, string> values, string prefix)
	{
		var keys = values
			.Keys.Where(key => key == prefix || key.StartsWith(prefix + "__", StringComparison.Ordinal))
			.ToArray();
		foreach (var key in keys)
			values.Remove(key);
	}

	static string Combine(string prefix, string segment) =>
		string.IsNullOrEmpty(prefix) ? segment : $"{prefix}:{segment}";

	static string ToEnvironmentKey(string path) => path.Replace(":", "__", StringComparison.Ordinal);
}

sealed class OptionsEnvironmentBuilder<TOptions>(TOptions options, string? sectionNameOverride = null)
	: IOptionsEnvironmentBuilder<TOptions>
{
	readonly List<Action<TOptions>> _overrides = [];
	readonly List<string> _ignorePaths = [];

	public IOptionsEnvironmentBuilder<TOptions> Override(params Action<TOptions>[] assignments)
	{
		ArgumentNullException.ThrowIfNull(assignments);
		if (assignments.Length == 0)
			throw new ArgumentException("At least one assignment action is required.", nameof(assignments));

		_overrides.AddRange(assignments);
		return this;
	}

	public IOptionsEnvironmentBuilder<TOptions> Ignore(params Expression<Func<TOptions, object?>>[] selectors)
	{
		ArgumentNullException.ThrowIfNull(selectors);
		if (selectors.Length == 0)
			throw new ArgumentException("At least one selector is required.", nameof(selectors));

		foreach (var selector in selectors)
		{
			ArgumentNullException.ThrowIfNull(selector);
			_ignorePaths.Add(OptionsHelper.PathFor(selector));
		}

		return this;
	}

	[RequiresUnreferencedCode(
		"OptionsHelper.Environment inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	public IReadOnlyDictionary<string, string> Build()
	{
		return OptionsEnvironmentHelper.BuildEnvironmentVariables(
			options,
			sectionNameOverride,
			_overrides,
			_ignorePaths
		);
	}
}

sealed class OptionsArgumentsBuilder<TOptions>(TOptions options, string? sectionNameOverride = null)
	: IOptionsArgumentsBuilder<TOptions>
{
	readonly List<Action<TOptions>> _overrides = [];
	readonly List<string> _ignorePaths = [];

	public IOptionsArgumentsBuilder<TOptions> Override(params Action<TOptions>[] assignments)
	{
		ArgumentNullException.ThrowIfNull(assignments);
		if (assignments.Length == 0)
			throw new ArgumentException("At least one assignment action is required.", nameof(assignments));

		_overrides.AddRange(assignments);
		return this;
	}

	public IOptionsArgumentsBuilder<TOptions> Ignore(params Expression<Func<TOptions, object?>>[] selectors)
	{
		ArgumentNullException.ThrowIfNull(selectors);
		if (selectors.Length == 0)
			throw new ArgumentException("At least one selector is required.", nameof(selectors));

		foreach (var selector in selectors)
		{
			ArgumentNullException.ThrowIfNull(selector);
			_ignorePaths.Add(OptionsHelper.PathFor(selector));
		}

		return this;
	}

	[RequiresUnreferencedCode(
		"OptionsHelper.Arguments inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	public string[] Build()
	{
		ArgumentNullException.ThrowIfNull(options);

		var sectionName = string.IsNullOrWhiteSpace(sectionNameOverride)
			? OptionsHelper.SectionNameFor<TOptions>()
			: sectionNameOverride;

		Dictionary<string, string> values = new(StringComparer.Ordinal);
		foreach (var entry in OptionsInstanceFlattener.Flatten(options))
		{
			if (entry.IsNull)
				continue;

			values[entry.Path] = entry.Value;
		}

		foreach (var assignment in _overrides)
		{
			ArgumentNullException.ThrowIfNull(assignment);
			foreach (var entry in OptionsHelper.BuildEntriesFromActions(sectionName, [assignment]))
				values[entry.KeyPath] = entry.Value ?? string.Empty;
		}

		foreach (var memberPath in _ignorePaths)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(memberPath);
			var prefix = memberPath.Replace('.', ':');
			var keys = values
				.Keys.Where(key => key == prefix || key.StartsWith(prefix + ":", StringComparison.Ordinal))
				.ToArray();
			foreach (var key in keys)
				values.Remove(key);
		}

		return
		[
			.. values
				.OrderBy(static pair => pair.Key, StringComparer.Ordinal)
				.Select(pair => $"--{sectionName}:{pair.Key}={pair.Value}"),
		];
	}
}
