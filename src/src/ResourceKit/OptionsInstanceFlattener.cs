using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Purview.Aspire.ResourceKit;

readonly record struct OptionsInstanceEntry(string Path, string Value, bool IsNull);

static class OptionsInstanceFlattener
{
	static readonly HashSet<Type> LeafTypes =
	[
		typeof(string),
		typeof(bool),
		typeof(byte),
		typeof(sbyte),
		typeof(short),
		typeof(ushort),
		typeof(int),
		typeof(uint),
		typeof(long),
		typeof(ulong),
		typeof(float),
		typeof(double),
		typeof(decimal),
		typeof(char),
		typeof(Guid),
		typeof(DateTime),
		typeof(DateOnly),
		typeof(TimeOnly),
		typeof(TimeSpan),
		typeof(DateTimeOffset),
		typeof(Uri),
	];

	[RequiresUnreferencedCode(
		"OptionsHelper flattening inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	internal static List<OptionsInstanceEntry> Flatten<TOptions>(TOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);

		List<OptionsInstanceEntry> entries = [];
		FlattenCore(options, string.Empty, entries, [new ReferenceComparer()]);
		return entries;
	}

	[RequiresUnreferencedCode(
		"OptionsHelper flattening inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	static void FlattenCore(object? value, string path, List<OptionsInstanceEntry> entries, HashSet<object> stack)
	{
		if (value is null)
		{
			entries.Add(new(path, string.Empty, IsNull: true));
			return;
		}

		var type = value.GetType();
		if (IsLeaf(type))
		{
			entries.Add(new(path, ToInvariantString(value), IsNull: false));
			return;
		}

		if (!stack.Add(value))
			return;

		try
		{
			if (value is IDictionary dictionary)
			{
				foreach (DictionaryEntry entry in dictionary)
				{
					FlattenCore(
						entry.Value,
						Combine(path, Convert.ToString(entry.Key, CultureInfo.InvariantCulture) ?? string.Empty),
						entries,
						stack
					);
				}

				return;
			}

			if (value is IEnumerable enumerable)
			{
				var index = 0;
				foreach (var item in enumerable)
				{
					FlattenCore(item, Combine(path, index.ToString(CultureInfo.InvariantCulture)), entries, stack);
					index++;
				}

				return;
			}

			foreach (
				var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			)
			{
				if (!property.CanRead || property.GetIndexParameters().Length != 0)
					continue;

				// A computed get-only leaf (for example ResourceKitUrl.IsAbsolute) cannot be configured,
				// so it is not part of the options surface emitted for configuration.
				if (property.SetMethod is null && IsLeaf(property.PropertyType))
					continue;

				FlattenCore(property.GetValue(value), Combine(path, property.Name), entries, stack);
			}
		}
		finally
		{
			stack.Remove(value);
		}
	}

	[RequiresUnreferencedCode(
		"OptionsHelper flattening inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	static bool IsLeaf(Type type)
	{
		var underlying = Nullable.GetUnderlyingType(type);
		if (underlying is not null)
			type = underlying;

		return LeafTypes.Contains(type) || type.IsEnum;
	}

	static string ToInvariantString(object value)
	{
		return value switch
		{
			null => string.Empty,
			bool boolValue => boolValue ? "true" : "false",
			DateOnly dateOnly => dateOnly.ToString("O", CultureInfo.InvariantCulture),
			DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
			DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", CultureInfo.InvariantCulture),
			TimeOnly timeOnly => timeOnly.ToString("O", CultureInfo.InvariantCulture),
			TimeSpan timeSpan => timeSpan.ToString(),
			Uri uri => uri.ToString(),
			_ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
		};
	}

	static string Combine(string prefix, string segment) =>
		string.IsNullOrEmpty(prefix) ? segment : $"{prefix}:{segment}";

	sealed class ReferenceComparer : IEqualityComparer<object>
	{
		public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

		public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
	}
}
