namespace RentalTrack.Tests.Harness;

/// <summary>Base for every scenario. Each test starts from the sample data and a browser that isn't signed in.</summary>
public abstract class Scenario(AppFixture fx) : IAsyncLifetime
{
    private readonly List<RentalApp> _people = [];

    protected Database Db => fx.Db;

    /// <summary>The person doing the test. They have to sign in first.</summary>
    protected RentalApp App { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Db.Reset();
        App = await fx.NewPerson();
        _people.Add(App);
    }

    /// <summary>A second person using the app at the same time.</summary>
    protected async Task<RentalApp> Another(string code)
    {
        var p = await fx.NewPerson();
        _people.Add(p);
        await p.SignIn(code);
        return p;
    }

    /// <summary>A second tab in the same browser.</summary>
    protected Task<RentalApp> NewTab() => fx.NewTab(App);

    public async ValueTask DisposeAsync()
    {
        foreach (var p in _people) await p.Page.Context.CloseAsync();
        GC.SuppressFinalize(this);
    }
}
