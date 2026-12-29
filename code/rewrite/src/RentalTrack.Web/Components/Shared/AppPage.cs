using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using RentalTrack.Core;

namespace RentalTrack.Web.Components.Shared;

/// <summary>
/// What every page shares: who's signed in, messages, and running clicks one at a time.
/// Pages show what the services give them. The rules are in RentalTrack.Core.
/// </summary>
public abstract class AppPage : ComponentBase
{
    /// <summary>Pages are drawn once, after they connect, so nothing is loaded twice.</summary>
    public static readonly IComponentRenderMode Live = new InteractiveServerRenderMode(prerender: false);

    [Inject] private AuthenticationStateProvider Auth { get; set; } = null!;
    [Inject] private UserMemoryStore Memories { get; set; } = null!;
    [Inject] private ILoggerFactory Logs { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;
    [Inject] protected NavigationManager Nav { get; set; } = null!;

    protected CurrentUser User { get; private set; } = null!;
    protected UserMemory Memory { get; private set; } = null!;

    public string Ok { get; protected set; } = "";
    public string Err { get; protected set; } = "";
    /// <summary>Goes up each time the page finishes reacting to something. Not shown to people.</summary>
    public int Seq { get; private set; }
    /// <summary>True once the page has its data.</summary>
    public bool Ready { get; private set; }

    private readonly SemaphoreSlim _turn = new(1);
    private bool _clicking, _leaving;
    private DateTime _lastUsed = DateTime.UtcNow;

    /// <summary>Gets what the page shows when it opens.</summary>
    protected abstract Task Load();

    protected override async Task OnInitializedAsync()
    {
        if (SignedIn.From((await Auth.GetAuthenticationStateAsync()).User) is not { } user)
        {
            Go("/signin");
            return;
        }
        User = user;
        Memory = Memories.For(user);
        await Load();
        Ready = !_leaving;
    }

    /// <summary>Runs a click. A second click while the first is still running is ignored, so nothing is saved twice.</summary>
    protected async Task Act(Func<Task> work)
    {
        if (_clicking || _leaving) return;
        _clicking = true;
        try { await React(work); }
        finally { _clicking = false; }
    }

    protected Task Act(Action work) => Act(() => { work(); return Task.CompletedTask; });

    /// <summary>Runs a change to a list that updates the page. These wait their turn, so the last choice wins.</summary>
    protected async Task React(Func<Task> work)
    {
        await _turn.WaitAsync();
        try
        {
            if (_leaving || !await StillSignedIn()) return;
            Ok = Err = "";
            await work();
        }
        catch (RuleException ex)
        {
            Err = ex.Message;
        }
        catch (Exception ex) when (ex is not JSDisconnectedException)
        {
            Logs.CreateLogger(GetType()).LogError(ex, "{User} got an error on {Url}", User.Code, Nav.Uri);
            Err = "Something went wrong. Load the page again and check what was saved.";
        }
        finally
        {
            if (!_leaving) Seq++;
            _turn.Release();
        }
    }

    protected void Go(string address)
    {
        _leaving = true;
        Nav.NavigateTo(address, forceLoad: true);
    }

    private async Task<bool> StillSignedIn()
    {
        var idle = DateTime.UtcNow - _lastUsed;
        if (idle > SignedIn.IdleLimit || !Memories.Has(User)) // looking it up also keeps it from expiring
        {
            Go("/signin?ret=" + Uri.EscapeDataString(new Uri(Nav.Uri).PathAndQuery));
            return false;
        }
        _lastUsed = DateTime.UtcNow;
        if (idle > TimeSpan.FromSeconds(30)) await Js.InvokeVoidAsync("fetch", "/ping");
        return true;
    }
}
