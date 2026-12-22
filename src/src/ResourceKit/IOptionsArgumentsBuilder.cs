using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;

namespace Purview.Aspire.ResourceKit;

/// <summary>
/// Builds command-line arguments from a populated options object.
/// </summary>
/// <typeparam name="TOptions">The root options type.</typeparam>
public interface IOptionsArgumentsBuilder<TOptions>
{
	/// <summary>
	/// Overrides one or more values using assignment expressions.
	/// </summary>
	/// <param name="assignments">One or more assignment actions.</param>
	/// <returns>The same builder.</returns>
	IOptionsArgumentsBuilder<TOptions> Override(params Action<TOptions>[] assignments);

	/// <summary>
	/// Ignores one or more values using member selectors.
	/// </summary>
	/// <param name="selectors">The member selectors to ignore.</param>
	/// <returns>The same builder.</returns>
	IOptionsArgumentsBuilder<TOptions> Ignore(params Expression<Func<TOptions, object?>>[] selectors);

	/// <summary>
	/// Builds the collected entries as command-line arguments.
	/// </summary>
	/// <returns>The generated command-line arguments.</returns>
	[RequiresUnreferencedCode(
		"OptionsHelper.Arguments inspects options properties by reflection. Use it from tests and tooling, or preserve the options types' metadata."
	)]
	string[] Build();
}
