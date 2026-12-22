// Every test class in this project starts an AppHost. Keep the two AppHost fixtures in this process
// serial so they never compete for the same dynamically probed endpoint port, and give each target
// framework its own non-overlapping port range because 'dotnet test' starts the framework test apps
// in parallel.
[assembly: NotInParallel]

namespace Purview.Aspire.ResourceKit.Example;

/// <summary>
/// Isolates the Aspire port allocations of this project's target-framework test apps from one another
/// and from the other integration test project.
/// </summary>
static class TestProcessConfiguration
{
	internal const string PortRangeVariable = "ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE";

	[Before(TestSession)]
	public static void ConfigureAspirePortRange()
	{
		var major = TargetFrameworkMajorVersion();
		var start = 30000 + ((Math.Max(major, 10) - 10) * 10000);
		var end = Math.Min(start + 9999, 60000);
		Environment.SetEnvironmentVariable(PortRangeVariable, $"{start}-{end}");
	}

	static int TargetFrameworkMajorVersion()
	{
		const string marker = "Version=v";
		var name = AppContext.TargetFrameworkName;
		var index = name?.IndexOf(marker, StringComparison.Ordinal) ?? -1;

		return index >= 0 && int.TryParse(name.AsSpan(index + marker.Length, 2), out var major) ? major : 10;
	}
}
