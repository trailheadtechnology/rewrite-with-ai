using System.Diagnostics;
using Microsoft.Playwright;
using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Apps;

/// <summary>The Blazor app in code/rewrite. Its controls have the names in <see cref="Ui"/> as their ids.</summary>
public sealed class NewApp(IPage page, string baseUrl, AppFixture fx) : RentalApp(page, baseUrl)
{
    public static Process Start(string codeRoot, int port, string server) => throw new NotImplementedException("Stage 3");
    public override int RunNightlyJob() => throw new NotImplementedException("Stage 4");
    protected override string MarkScript => "";
    protected override string SettledScript => "";
    public override Screen Where => Screen.Other;
    public override Task Open(Screen screen, int id = 0) => throw new NotImplementedException(fx.AppName);
    public override Task OpenSignIn(string returnTo) => throw new NotImplementedException();
    protected override string Css(string name) => "#" + name;
}
