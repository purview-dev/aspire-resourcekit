using TUnit.Aspire;

namespace Purview.Aspire.ResourceKit.Example.Fixtures;

public abstract class ExampleAppHostFixtureBase<TAppHost> : AspireFixture<TAppHost>
	where TAppHost : class;
