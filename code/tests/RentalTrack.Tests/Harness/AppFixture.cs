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
    private Process? _app, _other;
    private IPlaywright? _pw;
    private IBrowser? _browser;
    private string _url = "", _otherUrl = "";

    public string AppName { get; } = (Environment.GetEnvironmentVariable("RENTALTRACK_APP") ?? "old").ToLowerInvariant();
    public Database Db { get; } = new(Environment.GetEnvironmentVariable("RENTALTRACK_SERVER") ?? @".\SQLEXPRESS");
    private string RebuildCmd => Path.Combine(CodeRoot, "legacy", "Database", "rebuild.cmd");
    public string CodeRoot { get; } = FindCodeRoot();

    public async ValueTask InitializeAsync()
    {
        // The side-by-side comparison uses both apps on one database
        var usesNew = AppName == "new" || Environment.GetEnvironmentVariable("RENTALTRACK_PICTURES") != null;
        Db.Rebuild(RebuildCmd, usesNew ? Path.Combine(CodeRoot, "rewrite", "database", "apply.cmd") : null);

        var port = FreePort();
        _url = $"http://localhost:{port}";
        _app = StartApp(AppName, port);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => StopApp();
        await WaitUntilUp(_app, _url);

        _pw = await Playwright.CreateAsync();
        _browser = await _pw.Chromium.LaunchAsync(new() { Channel = "msedge", Headless = true });
    }

    private Process StartApp(string name, int port) => name switch
    {
        "old" => OldApp.Start(CodeRoot, port),
        "new" => NewApp.Start(CodeRoot, port, Db.Server),
        _ => throw new InvalidOperationException("RENTALTRACK_APP must be old or new, not " + name)
    };

    /// <summary>A new browser with its own cookies, like another person at another desk.</summary>
    public Task<RentalApp> NewPerson() => NewPerson(AppName, _url);

    /// <summary>Another tab in the same browser, so with the same sign-in.</summary>
    public async Task<RentalApp> NewTab(RentalApp app)
    {
        var page = await app.Page.Context.NewPageAsync();
        return app is OldApp ? new OldApp(page, app.BaseUrl, this) : new NewApp(page, app.BaseUrl, this);
    }

    /// <summary>For comparing the two apps. Starts the other one the first time.</summary>
    public async Task<RentalApp> NewPersonOnTheOtherApp()
    {
        var name = AppName == "old" ? "new" : "old";
        if (_other == null)
        {
            var port = FreePort();
            _otherUrl = $"http://localhost:{port}";
            _other = StartApp(name, port);
            await WaitUntilUp(_other, _otherUrl);
        }
        return await NewPerson(name, _otherUrl);
    }

    private async Task<RentalApp> NewPerson(string name, string url)
    {
        var ctx = await _browser!.NewContextAsync(new() { Locale = "en-US", ViewportSize = new() { Width = 1280, Height = 900 } });
        ctx.SetDefaultTimeout(15000);
        var page = await ctx.NewPageAsync();
        page.Dialog += async (_, d) => await d.AcceptAsync();
        return name == "old" ? new OldApp(page, url, this) : new NewApp(page, url, this);
    }

    private static async Task WaitUntilUp(Process app, string url)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        var until = DateTime.UtcNow.AddSeconds(120);
        while (true)
        {
            if (app.HasExited) throw new InvalidOperationException("The app stopped while starting, exit code " + app.ExitCode);
            try
            {
                if ((await http.GetAsync(url + "/")).StatusCode == HttpStatusCode.OK) return;
            }
            catch (HttpRequestException) { }
            if (DateTime.UtcNow > until) throw new TimeoutException("The app didn't start at " + url);
            await Task.Delay(250);
        }
    }

    private void StopApp()
    {
        foreach (var p in new[] { _app, _other })
        {
            try { if (p is { HasExited: false }) p.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser != null) await _browser.DisposeAsync();
        _pw?.Dispose();
        StopApp();
        Db.Rebuild(RebuildCmd, null);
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
