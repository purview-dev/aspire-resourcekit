using TUnit.Aspire;

namespace Purview.Aspire.ResourceKit.Example.Fixtures;

public abstract class ExampleAppHostFixtureBase<TAppHost> : AspireFixture<TAppHost>
	where TAppHost : class
{
	// Building the shared Project V2 build resource can take longer than the default 60s when several
	// integration test projects start AppHosts in parallel on a busy machine.
	protected override TimeSpan ResourceTimeout => TimeSpan.FromMinutes(2);
}
