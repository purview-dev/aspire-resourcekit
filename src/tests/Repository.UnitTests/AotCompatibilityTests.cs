using System.Xml.Linq;

namespace Purview.Aspire.ResourceKit.Repository;

/// <summary>
/// Guards the AOT/trimming declaration on the runtime package and the AOT consumer in
/// <c>verify-consumers</c>.
/// </summary>
public sealed class AotCompatibilityTests
{
	[Test]
	public async Task RuntimeProject_GivenRepository_IsAotCompatible(CancellationToken cancellationToken)
	{
		// Arrange
		cancellationToken.ThrowIfCancellationRequested();
		var project = XDocument.Load(
			Path.Combine(RepositoryPaths.Root, "src", "src", "ResourceKit", "ResourceKit.csproj")
		);

		// Act
		var value = project
			.Descendants()
			.FirstOrDefault(element => element.Name.LocalName == "IsAotCompatible")
			?.Value.Trim();

		// Assert
		await Assert
			.That(value)
			.IsEqualTo("true")
			.Because(
				"the runtime project must keep the trim and AOT analyzers enabled so generated and "
					+ "reflection-based APIs stay annotated deliberately."
			);
	}

	[Test]
	public async Task VerifyConsumers_GivenScript_BuildsAnAotAnalyzerConsumer(CancellationToken cancellationToken)
	{
		// Arrange
		cancellationToken.ThrowIfCancellationRequested();
		var script = XDocument.Load(Path.Combine(RepositoryPaths.Root, "scripts", "verify-consumers.proj"));

		// Act
		var target = script
			.Descendants()
			.FirstOrDefault(element =>
				element.Name.LocalName == "Target" && element.Attribute("Name")?.Value == "BuildAotConsumer"
			);
		var entryDependencies = script
			.Descendants()
			.FirstOrDefault(element =>
				element.Name.LocalName == "Target" && element.Attribute("Name")?.Value == "VerifyConsumers"
			)
			?.Attribute("DependsOnTargets")
			?.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.ToArray();
		var lines = target
			?.Descendants()
			.Where(static element => element.Name.LocalName == "WriteLinesToFile")
			.FirstOrDefault(static element =>
				(element.Attribute("File")?.Value ?? string.Empty).Contains(
					"ConsumerAot.csproj",
					StringComparison.Ordinal
				)
			);

		// Assert
		await Assert.That(target).IsNotNull();
		await Assert.That(entryDependencies).Contains("BuildAotConsumer");
		await Assert.That(lines?.Attribute("Lines")?.Value).Contains("<IsAotCompatible>true</IsAotCompatible>");
	}
}
