using System.Text.RegularExpressions;
using Microsoft.Playwright;
using RentalTrack.Tests.Apps;
using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Compare;

/// <summary>
/// Opens each page in both apps on the same data, lists the differences in the text, and saves a picture of each.
/// It isn't part of the normal run. Use compare.cmd.
/// </summary>
public class SideBySide(AppFixture fx)
{
    private sealed record Shot(string Name, string Who, Screen Screen, int Id = 0, Func<RentalApp, Task>? Then = null, bool Reset = false);

    private static readonly Shot[] Shots =
    [
        new("signin", "", Screen.SignIn),
        new("signin-error", "", Screen.SignIn, 0, async a => { await a.Set(Ui.SignIn.Code, "OLD1"); await a.Press(Ui.SignIn.Go); }),
        new("home-counter", "CTR1", Screen.Home),
        new("home-admin", "ADMIN", Screen.Home),
        new("home-find", "MGR1", Screen.Home, 0, async a => { await a.Set(Ui.Home.Find, "marlow"); await a.Press(Ui.Home.Go); }),
        new("home-find-none", "MGR1", Screen.Home, 0, async a => { await a.Set(Ui.Home.Find, "zzz"); await a.Press(Ui.Home.Go); }),
        new("home-find-number", "MGR1", Screen.Home, 0, async a => { await a.Set(Ui.Home.Find, "R-9"); await a.Press(Ui.Home.Go); }),
        new("rentals", "CTR1", Screen.Rentals),
        new("rentals-all", "CTR1", Screen.Rentals, 0, a => a.Choose(Ui.Rentals.Status, "All")),
        new("rentals-all-page11", "CTR1", Screen.Rentals, 0, async a => { await a.Choose(Ui.Rentals.Status, "All"); await a.PressPage(Ui.Rentals.RentalList, "..."); }),
        new("rentals-customers", "CTR1", Screen.Rentals, 0, async a => { await a.Press(Ui.Rentals.TabCustomers); await a.PressPage(Ui.Rentals.CustomerList, "2"); }),
        new("rentals-invoices", "CTR1", Screen.Rentals, 0, a => a.Press(Ui.Rentals.TabInvoices)),
        new("rentals-none", "CTR1", Screen.Rentals, 0, async a => { await a.Set(Ui.Rentals.Search, "zzz"); await a.Press(Ui.Rentals.Go); }),
        new("rental-open", "CTR1", Screen.Rental, 1048),
        new("rental-late", "MGR1", Screen.Rental, 1041),
        new("rental-returned", "MGR1", Screen.Rental, 1038),
        new("rental-invoiced", "CTR1", Screen.Rental, 1001),
        new("new", "CTR1", Screen.RentalNew),
        new("new-credit", "CTR1", Screen.RentalNew, 0, a => a.Choose(Ui.New.Customer, "Hill Roofing (C101)")),
        new("new-items", "CTR1", Screen.RentalNew, 0, a => NewRental(a, 0)),
        new("new-items-added", "CTR1", Screen.RentalNew, 0, a => NewRental(a, 1)),
        new("new-confirm", "CTR1", Screen.RentalNew, 0, async a => { await NewRental(a, 1); await a.Press(Ui.Items.Next); }),
        new("return", "CTR1", Screen.RentalReturn, 1048),
        new("return-error", "CTR1", Screen.RentalReturn, 1048, async a => { await a.SetInRow(Ui.Return.Items, 0, "Returning", "5"); await a.Press(Ui.Return.Recalculate); }),
        new("return-done-late", "CTR1", Screen.RentalReturn, 1041, a => a.Press(Ui.Return.Complete), true),
        new("return-done-part", "CTR1", Screen.RentalReturn, 1048, async a => { await a.SetInRow(Ui.Return.Items, 0, "Back", "off"); await a.Press(Ui.Return.Complete); }, true),
        new("extend", "CTR1", Screen.RentalExtend, 1048),
        new("extend-done", "CTR1", Screen.RentalExtend, 1048, async a => { await a.Set(Ui.Extend.NewDue, "2026-10-24"); await a.Press(Ui.Extend.Save); }, true),
        new("damage", "CTR1", Screen.Damage, 1048),
        new("damage-added", "CTR1", Screen.Damage, 1048, async a => { await a.Press(Ui.Damage.Calculate); await a.Press(Ui.Damage.Add); }, true),
        new("customers", "CTR1", Screen.Customers),
        new("customers-none", "CTR1", Screen.Customers, 0, async a => { await a.Set(Ui.Customers.Name, "zzz"); await a.Press(Ui.Customers.Go); }),
        new("customer-counter", "CTR1", Screen.Customer, 1),
        new("customer-manager", "MGR1", Screen.Customer, 10),
        new("customer-new", "CTR1", Screen.Customer),
        new("customer-new-required", "CTR1", Screen.Customer, 0, a => a.PressBlocked(Ui.Customer.Save)),
        new("statement", "CTR1", Screen.Statement, 1),
        new("invoicing", "CTR1", Screen.Invoicing),
        new("invoicing-preview", "CTR1", Screen.Invoicing, 1038),
        new("invoicing-not-ready", "CTR1", Screen.Invoicing, 1048),
        new("invoice-counter", "CTR1", Screen.Invoice, 879),
        new("invoice-manager", "MGR1", Screen.Invoice, 879),
        new("invoice-void-button", "MGR1", Screen.Invoice, 843),
        new("invoice-paid", "MGR1", Screen.Invoice, 110),
        new("invoice-print", "CTR1", Screen.InvoicePrint, 879),
        new("credit", "MGR1", Screen.CreditMemo, 879),
        new("payments", "CTR1", Screen.Payments),
        new("payments-customer", "CTR1", Screen.Payments, 10),
        new("equipment-counter", "CTR1", Screen.EquipmentList),
        new("equipment-manager", "MGR1", Screen.EquipmentList, 0, async a => { await a.Set(Ui.EquipmentList.Inactive, "on"); await a.Press(Ui.EquipmentList.Go); }),
        new("equipment-edit-counter", "CTR1", Screen.Equipment, 1),
        new("equipment-edit-manager", "MGR1", Screen.Equipment, 1),
        new("equipment-new", "MGR1", Screen.Equipment),
        new("categories", "MGR1", Screen.Categories),
        new("categories-edit", "MGR1", Screen.Categories, 0, a => a.PressInRow(Ui.Categories.List, 1, "Edit")),
        new("inventory", "MGR1", Screen.Inventory),
        new("shop", "CTR1", Screen.Shop),
        new("shop-closing", "CTR1", Screen.Shop, 0, a => a.PressInRow(Ui.Shop.List, 0, "Close")),
        new("shop-closed", "CTR1", Screen.Shop, 0, a => a.Press(Ui.Shop.ShowClosed)),
        new("report-out", "CTR1", Screen.RentalsOut),
        new("report-overdue", "CTR1", Screen.Overdue),
        new("report-utilization", "CTR1", Screen.Utilization),
        new("report-revenue", "MGR1", Screen.Revenue),
        new("report-aging", "MGR1", Screen.Aging),
        new("report-aging-detail", "MGR1", Screen.Aging, 0, async a => await a.PressInRow(Ui.Aging.List, 0, (await a.Table(Ui.Aging.List)).Rows[0].Cells[0])),
        new("settings", "ADMIN", Screen.Settings),
        new("settings-edit", "ADMIN", Screen.Settings, 0, a => a.PressInRow(Ui.Settings.List, 0, "Edit")),
        new("employees", "ADMIN", Screen.Employees)
    ];

    private static async Task NewRental(RentalApp a, int qty)
    {
        await a.Set(Ui.New.Customer, "Hill Roofing (C101)");
        await a.Set(Ui.New.Po, "PO-77");
        await a.Press(Ui.New.Next);
        if (qty == 0) return;
        await a.Set(Ui.Items.Qty, qty.ToString());
        await a.Press(Ui.Items.Add);
    }

    [Fact(Explicit = true)]
    public async Task Compare_every_page()
    {
        var folder = Environment.GetEnvironmentVariable("RENTALTRACK_PICTURES")
            ?? throw new InvalidOperationException("Set RENTALTRACK_PICTURES to a folder for the pictures.");
        var only = Environment.GetEnvironmentVariable("RENTALTRACK_COMPARE") ?? "";
        Directory.CreateDirectory(folder);
        var report = new List<string>();
        foreach (var s in Shots.Where(s => s.Name.StartsWith(only)))
        {
            fx.Db.Reset();
            var text = new string[2];
            for (var i = 0; i < 2; i++)
            {
                if (s.Reset) fx.Db.Reset();
                var app = i == 0 ? await fx.NewPerson() : await fx.NewPersonOnTheOtherApp();
                try
                {
                    if (s.Who != "") await app.SignIn(s.Who);
                    await app.Open(s.Screen, s.Id);
                    if (s.Then != null) await s.Then(app);
                    await app.Page.ScreenshotAsync(new() { Path = Path.Combine(folder, $"{s.Name}-{(app is OldApp ? "old" : "new")}.png"), FullPage = true });
                    text[app is OldApp ? 0 : 1] = await app.Page.EvaluateAsync<string>(ReadPage);
                }
                catch (Exception ex)
                {
                    text[app is OldApp ? 0 : 1] = "Couldn't open it: " + ex.Message.Split('\n')[0];
                }
                await app.Page.Context.CloseAsync();
            }
            var (old, now) = (Words(text[0]), Words(text[1]));
            if (text.Any(t => t.StartsWith("Couldn't open it"))) { report.Add($"{s.Name}: FAILED\n    old: {text[0]}\n    new: {text[1]}"); continue; }
            if (old.SequenceEqual(now)) { report.Add($"{s.Name}: same text"); continue; }
            var at = old.Zip(now).TakeWhile(p => p.First == p.Second).Count();
            report.Add($"{s.Name}: different from word {at}\n    old: {string.Join(" ", old.Skip(Math.Max(0, at - 3)).Take(25))}\n    new: {string.Join(" ", now.Skip(Math.Max(0, at - 3)).Take(25))}");
        }
        await File.WriteAllLinesAsync(Path.Combine(folder, "report.txt"), report, TestContext.Current.CancellationToken);
    }

    /// <summary>Everything a person can see, in order: text, [buttons], {boxes and lists}, and *bold red* style marks.</summary>
    private const string ReadPage = """
        () => {
          const out = [];
          const walk = n => {
            if (n.nodeType === 3) { if (n.textContent.trim()) out.push(n.textContent.trim()); return; }
            if (n.nodeType !== 1 || ["SCRIPT", "STYLE", "TITLE", "DIALOG"].includes(n.tagName)) return;
            const css = getComputedStyle(n);
            if (css.display === "none" || css.visibility === "hidden" || n.type === "hidden") return;
            if (n.tagName === "INPUT") {
              if (["submit", "button"].includes(n.type)) out.push("[" + n.value + "]");
              else if (["checkbox", "radio"].includes(n.type)) out.push(n.checked ? "{x}" : "{ }");
              else out.push("{" + n.type + ":" + n.value + "}");
              return;
            }
            if (n.tagName === "TEXTAREA") { out.push("{" + n.value + "}"); return; }
            if (n.tagName === "SELECT") { out.push("{" + n.selectedOptions[0]?.text + " of " + [...n.options].map(o => o.text).join(",") + "}"); return; }
            if (n.tagName === "BUTTON" && !n.classList.contains("link")) { out.push("[" + n.innerText + "]"); return; }
            if (n.tagName === "TR" && css.backgroundColor !== "rgba(0, 0, 0, 0)") out.push("(row " + css.backgroundColor + ")");
            n.childNodes.forEach(walk);
          };
          walk(document.body);
          return out.join(" ");
        }
        """;

    private static string[] Words(string s) => Regex.Split(Regex.Replace(Regex.Replace(s.Trim(), @"\s+([,.):;%])", "$1"), @"\(\s+", "("), @"\s+");
}
