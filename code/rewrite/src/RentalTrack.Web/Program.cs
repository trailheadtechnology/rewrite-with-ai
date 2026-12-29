using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using RentalTrack.Core;
using RentalTrack.Web;
using RentalTrack.Web.Components;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Fmt.Culture;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("RentalTrack")
    ?? throw new InvalidOperationException("The RentalTrack connection string is missing from appsettings.json.");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<UserMemoryStore>();
builder.Services.AddSingleton(new Db(connection));
builder.Services.AddRentalTrack();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "RentalTrack";
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.LoginPath = "/signin";
    o.ReturnUrlParameter = "ret";
    o.ExpireTimeSpan = SignedIn.IdleLimit;
    // Every page starts the time over, not only those in the second half of it
    o.Events.OnCheckSlidingExpiration = c => { c.ShouldRenew = true; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c =>
    {
        c.Response.Redirect(SendOthersToAttribute.For(c.HttpContext));
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/error", createScopeForErrors: true);
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapPost("/signout", async (HttpContext http, UserMemoryStore memory) =>
{
    if (SignedIn.From(http.User) is { } user) memory.Forget(user);
    await http.SignOutAsync();
    return Results.LocalRedirect("/signin");
}).AddEndpointFilter(async (ctx, next) =>
{
    await ctx.HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>().ValidateRequestAsync(ctx.HttpContext);
    return await next(ctx);
});
// Pages call this while they're being used, so working on one page for a long time doesn't sign anyone out
app.MapGet("/ping", () => Results.NoContent());
app.MapOldAddresses();

app.Run();
