using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using RentalTrack.Core;

namespace RentalTrack.Web;

/// <summary>Turns the signed-in user into a cookie and back.</summary>
public static class SignedIn
{
    public static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(60);

    public static ClaimsPrincipal ToPrincipal(CurrentUser u) => new(new ClaimsIdentity(
    [
        new("emp", u.EmpId.ToString()), new("code", u.Code), new(ClaimTypes.Name, u.Name), new(ClaimTypes.Role, u.Role),
        new("branch", u.BranchId.ToString()), new("branchname", u.BranchName), new("session", u.SessionId)
    ], CookieAuthenticationDefaults.AuthenticationScheme));

    public static CurrentUser? From(ClaimsPrincipal? p) => p?.Identity?.IsAuthenticated != true ? null : new CurrentUser(
        int.Parse(p.FindFirstValue("emp")!), p.FindFirstValue("code")!, p.FindFirstValue(ClaimTypes.Name)!, p.FindFirstValue(ClaimTypes.Role)!,
        int.Parse(p.FindFirstValue("branch")!), p.FindFirstValue("branchname")!, p.FindFirstValue("session")!);

    /// <summary>Where to go after signing in. Only pages in this app, never another site.</summary>
    public static string SafeReturn(string? ret) =>
        ret != null && ret.StartsWith('/') && !ret.StartsWith("//") && !ret.StartsWith("/\\") ? ret : "/";
}

/// <summary>Where people go when a page isn't for their role. "{id}" is replaced from the page's own address.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SendOthersToAttribute(string path) : Attribute
{
    public static string For(HttpContext http)
    {
        var path = http.GetEndpoint()?.Metadata.GetMetadata<SendOthersToAttribute>()?.Path ?? "/";
        return path.Replace("{id}", http.GetRouteValue("Id")?.ToString());
    }

    public string Path => path;
}
