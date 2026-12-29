using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;
using RentalTrack.Tests.Apps;
using RentalTrack.Tests.Harness;

[assembly: AssemblyFixture(typeof(AppFixture))]
// Every test puts the database back first, so only one can run at a time.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace RentalTrack.Tests.Harness;

/// <summary>
/// Starts the app under test, the browser and the database once for the whole run.
/// RENTALTRACK_APP picks the app: old (default) or new. RENTALTRACK_SERVER picks the SQL Server.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    private Process? _app;
    private IPlaywright? _pw;
    private IBrowser? _browser;
    private string _url = "";

    public string AppName { get; } = (Environment.GetEnvironmentVariable("RENTALTRACK_APP") ?? "old").ToLowerInvariant();
    public Database Db { get; } = new(Environment.GetEnvironmentVariable("RENTALTRACK_SERVER") ?? @".\SQLEXPRESS");
    public string CodeRoot { get; } = FindCodeRoot();

    public async ValueTask InitializeAsync()
    {
        Db.Rebuild(Path.Combine(CodeRoot, "legacy", "Database", "rebuild.cmd"));

        var port = FreePort();
        _url = $"http://localhost:{port}";
        _app = AppName switch
        {
            "old" => OldApp.Start(CodeRoot, port),
            "new" => NewApp.Start(CodeRoot, port, Db.Server),
            _ => throw new InvalidOperationException("RENTALTRACK_APP must be old or new, not " + AppName)
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => StopApp();
        await WaitUntilUp();

        _pw = await Playwright.CreateAsync();
        _browser = await _pw.Chromium.LaunchAsync(new() { Channel = "msedge", Headless = true });
    }

    /// <summary>A new browser with its own cookies, like another person at another desk.</summary>
    public async Task<RentalApp> NewPerson()
    {
        var ctx = await _browser!.NewContextAsync(new() { Locale = "en-US", ViewportSize = new() { Width = 1280, Height = 900 } });
        ctx.SetDefaultTimeout(15000);
        var page = await ctx.NewPageAsync();
        page.Dialog += async (_, d) => await d.AcceptAsync();
        return AppName == "old" ? new OldApp(page, _url, this) : new NewApp(page, _url, this);
    }

    private async Task WaitUntilUp()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        var until = DateTime.UtcNow.AddSeconds(120);
        while (true)
        {
            if (_app!.HasExited) throw new InvalidOperationException("The app stopped while starting, exit code " + _app.ExitCode);
            try
            {
                if ((await http.GetAsync(_url + "/")).StatusCode == HttpStatusCode.OK) return;
            }
            catch (HttpRequestException) { }
            if (DateTime.UtcNow > until) throw new TimeoutException("The app didn't start at " + _url);
            await Task.Delay(250);
        }
    }

    private void StopApp()
    {
        try { if (_app is { HasExited: false }) _app.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser != null) await _browser.DisposeAsync();
        _pw?.Dispose();
        StopApp();
        Db.Reset();
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static string FindCodeRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "legacy", "Database"))) return d.FullName;
        throw new DirectoryNotFoundException("Can't find the code folder above " + AppContext.BaseDirectory);
    }
}
