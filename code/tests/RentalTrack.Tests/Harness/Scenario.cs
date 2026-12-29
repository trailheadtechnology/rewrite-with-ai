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

    /// <summary>
    /// Picks the expected result where J. Tower decided the new app should differ. The text is the question number in
    /// code/rewrite/QUESTIONS.md and the decision. The old app's result stays what it always was.
    /// </summary>
    protected T Decided<T>(string decision, T oldApp, T newApp)
    {
        _ = decision; // only for whoever reads the test
        return IsNew ? newApp : oldApp;
    }

    protected bool IsNew => fx.AppName == "new";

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
