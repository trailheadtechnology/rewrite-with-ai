using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Apps;

/// <summary>The Blazor app in code/rewrite. Its controls have the names in <see cref="Ui"/> as their ids.</summary>
public sealed class NewApp(IPage page, string baseUrl, AppFixture fx) : RentalApp(page, baseUrl)
{
    public static Process Start(string codeRoot, int port, string server)
    {
        // The same copy that start.cmd runs
        var web = Path.Combine(codeRoot, "rewrite", "publish", "web");
        var exe = Path.Combine(web, "RentalTrack.Web.exe");
        if (!File.Exists(exe)) throw new InvalidOperationException("The new app isn't built. Run code\\rewrite\\build.cmd first.");
        var psi = new ProcessStartInfo(exe, $"--urls http://localhost:{port}")
        {
            WorkingDirectory = web,
            UseShellExecute = false,
            RedirectStandardOutput = true
        };
        psi.Environment["ConnectionStrings__RentalTrack"] = $"Data Source={server};Initial Catalog=RentalTrack;Integrated Security=True;Encrypt=False";
        var p = Process.Start(psi)!;
        p.OutputDataReceived += (_, e) => { if (e.Data != null) Log.Add(e.Data); };
        p.BeginOutputReadLine();
        return p;
    }

    /// <summary>What the app wrote to its console, to help when a test fails.</summary>
    public static System.Collections.Concurrent.ConcurrentBag<string> Log { get; } = [];

    public override int RunNightlyJob() => Cmd.Run(Path.Combine(fx.CodeRoot, "rewrite", "nightly.cmd"), fx.Db.Server).Code;

    // The page counts up each time it finishes reacting to something. A new page starts without the mark.
    protected override string MarkScript => "window.__was = document.querySelector('[data-seq]')?.dataset.seq ?? 'none'";
    protected override string SettledScript => """
        (() => {
          const e = document.querySelector('[data-seq]');
          if (document.readyState !== 'complete') return false;
          if (location.pathname.endsWith('/print') || document.querySelector('[data-static]')) return window.__was === undefined;
          return e !== null && e.dataset.seq !== window.__was;
        })()
        """;

    public override Task PressBlocked(string button) => Press(button);

    private static readonly (Screen Screen, string Path)[] Pages =
    [
        (Screen.SignIn, "/signin"), (Screen.Home, "/"), (Screen.Rentals, "/rentals"), (Screen.Rental, "/rentals/{id}"),
        (Screen.RentalNew, "/rentals/new"), (Screen.RentalItems, "/rentals/new/items"), (Screen.RentalConfirm, "/rentals/new/confirm"),
        (Screen.RentalReturn, "/rentals/{id}/return"), (Screen.RentalExtend, "/rentals/{id}/extend"), (Screen.Damage, "/rentals/{id}/damage"),
        (Screen.Customers, "/customers"), (Screen.Customer, "/customers/{id}"), (Screen.Customer, "/customers/new"), (Screen.Statement, "/customers/{id}/statement"),
        (Screen.Invoicing, "/invoicing"), (Screen.Invoicing, "/invoicing/{id}"), (Screen.Invoice, "/invoices/{id}"),
        (Screen.InvoicePrint, "/invoices/{id}/print"), (Screen.CreditMemo, "/invoices/{id}/credit"), (Screen.Payments, "/payments"),
        (Screen.EquipmentList, "/equipment"), (Screen.Equipment, "/equipment/{id}"), (Screen.Equipment, "/equipment/new"),
        (Screen.Categories, "/equipment/categories"), (Screen.Inventory, "/equipment/inventory"), (Screen.Shop, "/shop"),
        (Screen.RentalsOut, "/reports/rentals-out"), (Screen.Overdue, "/reports/overdue"), (Screen.Utilization, "/reports/utilization"),
        (Screen.Revenue, "/reports/revenue"), (Screen.Aging, "/reports/aging"), (Screen.Settings, "/settings"), (Screen.Employees, "/employees")
    ];

    public override Screen Where
    {
        get
        {
            var path = new Uri(Page.Url).AbsolutePath;
            foreach (var (s, p) in Pages)
                if (Regex.IsMatch(path, "^" + p.Replace("{id}", "[0-9]+") + "$")) return s;
            return Screen.Other;
        }
    }

    public override Task Open(Screen screen, int id = 0) => Goto((screen, id) switch
    {
        (Screen.Customer, 0) => "/customers/new",
        (Screen.Equipment, 0) => "/equipment/new",
        (Screen.Invoicing, > 0) => $"/invoicing/{id}",
        (Screen.Payments, > 0) => $"/payments?customer={id}",
        (Screen.RentalsOut, > 0) => $"/reports/rentals-out?branch={id}",
        (Screen.Overdue, > 0) => $"/reports/overdue?branch={id}",
        _ => Pages.First(p => p.Screen == screen).Path.Replace("{id}", id.ToString())
    });

    public override Task OpenSignIn(string returnTo) => Goto("/signin?ret=" + Uri.EscapeDataString(returnTo));

    protected override string Css(string name) => "#" + name;
}
