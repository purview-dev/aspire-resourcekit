using System.Xml.Linq;

namespace Purview.Aspire.ResourceKit.Repository;

/// <summary>
/// Holds the repository to the two package-floor rules that are easy to break silently: no
/// out-of-support target framework may be reintroduced, and a <c>Microsoft.Extensions.*</c> package
/// must stay on the servicing band required by the lowest supported Aspire line.
/// </summary>
/// <remarks>
/// A higher-band <c>Microsoft.Extensions.*</c> reference is not a compile error in this repository -
/// it compiles because the .NET 11 SDK and runtime are installed - but it raises the dependency floor
/// a consumer inherits from the published package. The failure belongs here, not in a consumer's
/// restore.
/// </remarks>
public sealed class PackageToolchainTests
{
	static readonly string[] TargetFrameworkDeclarationNames =
	[
		"DefaultTargetFramework",
		"TargetFramework",
		"TargetFrameworks",
	];

	[Test]
	public async Task ShippedTargetFrameworks_GivenRepository_DeclareTheFloorAndNewestLeg(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		cancellationToken.ThrowIfCancellationRequested();
		var versions = XDocument.Load(Path.Combine(RepositoryPaths.Root, "src", "Versions.props"));
		var declarations = versions
			.Descendants()
			.Where(element => element.Name.LocalName is "DefaultTargetFramework" or "LatestTargetFramework")
			.ToDictionary(element => element.Name.LocalName, element => element.Value.Trim(), StringComparer.Ordinal);

		// Act
		var floor = declarations["DefaultTargetFramework"];
		var latest = declarations["LatestTargetFramework"];

		// Assert
		await Assert.That(floor).IsEqualTo("net10.0");
		await Assert
			.That(latest)
			.IsEqualTo("net11.0")
			.Because(
				"Purview.BuildSdk 2.x publishes net10.0 and net11.0; a change to the shipped set must be a "
					+ "deliberate edit to Versions.props and the package-shape assertion in verify-consumers."
			);
	}

	[Test]
	public async Task TargetFrameworkDeclarations_GivenRepository_DoNotReferenceOutOfSupportFrameworks(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		cancellationToken.ThrowIfCancellationRequested();
		var sourceRoot = Path.Combine(RepositoryPaths.Root, "src");
		var documents = Directory
			.EnumerateFiles(sourceRoot, "*.*proj", SearchOption.AllDirectories)
			.Concat(Directory.EnumerateFiles(sourceRoot, "*.props", SearchOption.AllDirectories))
			.Where(static path => !IsBuildOutput(path));

		// Act
		var offenders = documents
			.SelectMany(path =>
				XDocument
					.Load(path)
					.Descendants()
					.Where(element =>
						TargetFrameworkDeclarationNames.Contains(element.Name.LocalName, StringComparer.Ordinal)
					)
					.SelectMany(element =>
						element
							.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
							.Where(static framework => framework is "net8.0" or "net9.0")
							.Select(framework =>
								$"{Path.GetRelativePath(RepositoryPaths.Root, path)}: {element.Name.LocalName}={framework}"
							)
					)
			)
			.ToArray();

		// Assert
		await Assert
			.That(offenders)
			.IsEmpty()
			.Because(
				".NET 8 and .NET 9 are out of support. The shipped set is net10.0 (the floor) and net11.0 "
					+ "(the newest leg); reintroducing net8.0 or net9.0 silently commits the package to a "
					+ "runtime nobody is servicing."
			);
	}

	[Test]
	public async Task MicrosoftExtensionsPackages_GivenRepository_StayOnTheFloorServicingBand(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		cancellationToken.ThrowIfCancellationRequested();
		var packages = XDocument.Load(Path.Combine(RepositoryPaths.Root, "Directory.Packages.props"));
		var properties = packages
			.Descendants()
			.Where(element => element.Parent?.Name.LocalName == "PropertyGroup")
			.GroupBy(element => element.Name.LocalName, StringComparer.Ordinal)
			.ToDictionary(group => group.Key, group => group.Last().Value.Trim(), StringComparer.Ordinal);
		var floorVersion = properties["DotNetRuntimeVersion"];
		var floorMajor = floorVersion.Split('.')[0];

		// Act
		var offenders = packages
			.Descendants()
			.Where(element => element.Name.LocalName == "PackageVersion")
			.Select(element => new
			{
				Include = element.Attribute("Include")?.Value,
				Version = Resolve(element.Attribute("Version")?.Value, properties),
			})
			.Where(package => package.Include?.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal) == true)
			.Where(package =>
				package.Version is null || !package.Version.StartsWith($"{floorMajor}.", StringComparison.Ordinal)
			)
			.Select(package => $"{package.Include} {package.Version}")
			.ToArray();

		// Assert
		await Assert
			.That(offenders)
			.IsEmpty()
			.Because(
				$"The package must not inherit a higher Microsoft.Extensions.* band than the lowest "
					+ $"supported Aspire line requires. Every such package must resolve to {floorMajor}.x "
					+ "(the lowest compatible servicing band); otherwise every consumer is forced onto "
					+ "packages it does not need. See docs/wiki/project/Toolchain.md."
			);
	}

	[Test]
	public async Task YamlDotNetPin_GivenRepository_OverridesTheVulnerableTransitiveVersion(
		CancellationToken cancellationToken
	)
	{
		// Arrange
		cancellationToken.ThrowIfCancellationRequested();
		var packages = XDocument.Load(Path.Combine(RepositoryPaths.Root, "Directory.Packages.props"));
		var properties = packages
			.Descendants()
			.Where(element => element.Parent?.Name.LocalName == "PropertyGroup")
			.GroupBy(element => element.Name.LocalName, StringComparer.Ordinal)
			.ToDictionary(group => group.Key, group => group.Last().Value.Trim(), StringComparer.Ordinal);
		var exampleProjects = new[]
		{
			"src/src/Example.AppHost/Example.AppHost.csproj",
			"src/src/Example.ManualAppHost/Example.ManualAppHost.csproj",
		};

		// Act
		var pin = packages
			.Descendants()
			.Where(element => element.Name.LocalName == "PackageVersion")
			.FirstOrDefault(element => element.Attribute("Include")?.Value == "YamlDotNet");
		var pinnedVersion = Resolve(pin?.Attribute("Version")?.Value, properties);
		var missingDirectReferences = exampleProjects
			.Where(relative =>
				!XDocument
					.Load(Path.Combine(RepositoryPaths.Root, relative.Replace('/', Path.DirectorySeparatorChar)))
					.Descendants()
					.Where(element => element.Name.LocalName == "PackageReference")
					.Any(element => element.Attribute("Include")?.Value == "YamlDotNet")
			)
			.ToArray();

		// Assert
		await Assert
			.That(
				pinnedVersion is not null
					&& Version.TryParse(pinnedVersion, out var parsed)
					&& parsed >= new Version(18, 1, 2)
			)
			.IsTrue()
			.Because(
				"Aspire 17 pulls YamlDotNet 18.1.0 transitively and GHSA-r5w3-c3gf-w53h flags it as high "
					+ "severity; the central security pin must resolve at least 18.1.2 or restore fails with NU1903."
			);
		await Assert
			.That(missingDirectReferences)
			.IsEmpty()
			.Because(
				"the example AppHosts disable central package management, so the central pin does not reach "
					+ "them; each must reference YamlDotNet directly to override Aspire's vulnerable transitive version."
			);
	}

	static string? Resolve(string? value, Dictionary<string, string> properties)
	{
		if (value is null || value.Length < 3 || !value.StartsWith("$(", StringComparison.Ordinal) || value[^1] != ')')
			return value;

		var propertyName = value[2..^1];
		return properties.TryGetValue(propertyName, out var resolved) ? resolved : value;
	}

	static bool IsBuildOutput(string path)
	{
		var segments = path.Split(Path.DirectorySeparatorChar);
		return segments.Contains("bin", StringComparer.OrdinalIgnoreCase)
			|| segments.Contains("obj", StringComparer.OrdinalIgnoreCase);
	}
}
