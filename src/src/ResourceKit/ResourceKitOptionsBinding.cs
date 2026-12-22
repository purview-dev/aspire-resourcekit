using System.ComponentModel;
using System.Globalization;

namespace Purview.Aspire.ResourceKit;

/// <summary>
/// Provides AOT-safe scalar parsing helpers used by generated configuration binding code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ResourceKitOptionsBinding
{
	/// <summary>Parses a nullable string value as a boolean.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseBoolean(string? value, out bool result) => bool.TryParse(value, out result);

	/// <summary>Parses a nullable string value as a 32-bit integer.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseInt32(string? value, out int result) =>
		int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

	/// <summary>Parses a nullable string value as a 64-bit integer.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseInt64(string? value, out long result) =>
		long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

	/// <summary>Parses a nullable string value as a double.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseDouble(string? value, out double result) =>
		double.TryParse(
			value,
			NumberStyles.Float | NumberStyles.AllowThousands,
			CultureInfo.InvariantCulture,
			out result
		);

	/// <summary>Parses a nullable string value as a decimal.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseDecimal(string? value, out decimal result) =>
		decimal.TryParse(
			value,
			NumberStyles.Number | NumberStyles.AllowExponent,
			CultureInfo.InvariantCulture,
			out result
		);

	/// <summary>Parses a nullable string value as a GUID.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseGuid(string? value, out Guid result) => Guid.TryParse(value, out result);

	/// <summary>Parses a nullable string value as a UTC or offset-aware date and time.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseDateTime(string? value, out DateTime result) =>
		DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out result);

	/// <summary>Parses a nullable string value as a date and time with an offset.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseDateTimeOffset(string? value, out DateTimeOffset result) =>
		DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out result);

	/// <summary>Parses a nullable string value as a time span.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseTimeSpan(string? value, out TimeSpan result) =>
		TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out result);

	/// <summary>Parses a nullable string value as a relative or absolute URI.</summary>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseUri(string? value, out Uri? result)
	{
		if (value is not null && Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out var parsed))
		{
			result = parsed;
			return true;
		}

		result = null;
		return false;
	}

	/// <summary>Parses a nullable string value as an enum member.</summary>
	/// <typeparam name="TEnum">The enum type.</typeparam>
	/// <param name="value">The configuration value.</param>
	/// <param name="result">The parsed value when parsing succeeds.</param>
	/// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
	public static bool TryParseEnum<TEnum>(string? value, out TEnum result)
		where TEnum : struct, Enum
	{
		if (!string.IsNullOrEmpty(value) && Enum.TryParse(value, ignoreCase: true, out result))
			return true;

		result = default;
		return false;
	}
}
