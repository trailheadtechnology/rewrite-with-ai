using Microsoft.Extensions.Caching.Memory;
using RentalTrack.Core;

namespace RentalTrack.Web;

/// <summary>
/// Things the app remembers for someone while they're signed in, so they don't have to pick them again.
/// The rental or invoice being worked on isn't here. It's in the page's address, so two browser tabs can't mix them up.
/// </summary>
public sealed class UserMemory(CurrentUser user)
{
    public int HomeBranch { get; set; } = user.BranchId;
    public string RentalsTab { get; set; } = "R";
    /// <summary>The last customer looked at, or 0.</summary>
    public int CustomerId { get; set; }
    public string CustomerSearch { get; set; } = "";
    /// <summary>The new rental being written, if there is one.</summary>
    public RentalCart? Cart { get; set; }
    /// <summary>The branch and dates picked on reports. The dates are empty until a report uses them.</summary>
    public int ReportBranch { get; set; }
    public DateTime? ReportFrom { get; set; }
    public DateTime? ReportTo { get; set; }
    /// <summary>A message to show on the next page.</summary>
    public string Flash { get; set; } = "";

    public string TakeFlash()
    {
        var text = Flash;
        Flash = "";
        return text;
    }
}

/// <summary>Keeps each person's memory on the server until they sign out or have been away for a while.</summary>
public sealed class UserMemoryStore(IMemoryCache cache)
{
    public UserMemory For(CurrentUser user) => cache.GetOrCreate(Key(user), e =>
    {
        e.SlidingExpiration = SignedIn.IdleLimit + TimeSpan.FromMinutes(5);
        return new UserMemory(user);
    })!;

    /// <summary>False once they've signed out, in this tab or another one.</summary>
    public bool Has(CurrentUser user) => cache.TryGetValue(Key(user), out _);

    public void Forget(CurrentUser user) => cache.Remove(Key(user));

    private static string Key(CurrentUser user) => "memory:" + user.SessionId;
}
