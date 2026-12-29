using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Making, showing, printing and voiding invoices.</summary>
public class Invoices(AppFixture fx) : Scenario(fx)
{
    private string Newest() => Db.Text("""
        SELECT TOP 1 InvoiceNo, RentalID, InvoiceDate, DueDate, StatusCd, RentalAmt, DiscountAmt, LateFeeAmt, DamageAmt, TaxAmt, TotalAmt, AmtPaid
        FROM Invoices ORDER BY InvoiceID DESC
        """);

    private string NewestLines() => Db.Text("""
        SELECT LineNum, LineType, Descr, Qty, Amt FROM InvoiceLines WHERE InvoiceID = (SELECT MAX(InvoiceID) FROM Invoices) ORDER BY LineNum
        """);

    private async Task<string> Preview() => string.Join(" | ",
        await App.Read(Ui.Invoicing.Rental), await App.Read(Ui.Invoicing.Discount), await App.Read(Ui.Invoicing.Late),
        await App.Read(Ui.Invoicing.Damage), await App.Read(Ui.Invoicing.Tax), await App.Read(Ui.Invoicing.Total));

    [Fact]
    public async Task The_list_has_returned_rentals_that_are_not_invoiced()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoicing);
        var t = await App.Table(Ui.Invoicing.Ready);

        Assert.Equal(["Rental", "Customer", "Returned", "Charges"], t.Headers);
        Assert.Equal("""
            R-2036 | Fenwick Landscaping | 10/06/2026 | $180.00
            R-2039 | Tallgrass Electric | 10/08/2026 | $450.00
            R-2040 | Marlow Excavating | 10/09/2026 | $678.00
            R-2038 | Marlow Excavating | 10/10/2026 | $1,140.00
            R-2037 | Birchmont Masonry | 10/15/2026 | $600.30
            """.ReplaceLineEndings("\n"), t.Text);
    }

    [Fact]
    public async Task Damage_is_billed_but_not_taxed()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoicing);
        await App.PressInRow(Ui.Invoicing.Ready, 2, "R-2040");
        Assert.Equal("R-2040 - Marlow Excavating", await App.Read(Ui.Invoicing.Heading));
        Assert.Equal("Trencher | 1 | $540.00\nDamage - Cracked housing, Trencher | 1 | $138.00", (await App.Table(Ui.Invoicing.Lines)).Text);
        Assert.Equal("$540.00 | $0.00 | $0.00 | $138.00 | $32.40 | $710.40", await Preview());
        await App.Press(Ui.Invoicing.Create);

        Assert.Equal(Screen.Invoice, App.Where);
        Assert.Equal("INV-6026", await App.Read(Ui.Invoice.Number));
        Assert.Equal("Marlow Excavating", await App.Read(Ui.Invoice.Customer));
        Assert.Equal("R-2040", await App.Read(Ui.Invoice.Rental));
        Assert.Equal("10/19/2026", await App.Read(Ui.Invoice.Date));
        Assert.Equal("2026-11-18", await App.Read(Ui.Invoice.Due));
        Assert.Equal("Open", await App.Read(Ui.Invoice.Status));
        Assert.Equal("1 | Trencher | 1 | $540.00\n2 | Damage - Cracked housing, Trencher | 1 | $138.00", (await App.Table(Ui.Invoice.Lines)).Text);
        Assert.Equal("Rental $540.00 Damage $138.00 Tax $32.40 Total $710.40 Paid $0.00 Balance $710.40", await App.Read(Ui.Invoice.Totals));
        Assert.Equal("INV-6026 | 1040 | 2026-10-19 | 2026-11-18 | O | 540.0000 | 0.0000 | 0.0000 | 138.0000 | 32.4000 | 710.4000 | 0.0000", Newest());
        Assert.Equal("1 | R | Trencher | 1 | 540.0000\n2 | D | Damage - Cracked housing, Trencher | 1 | 138.0000", NewestLines());
        Assert.Equal("I", Db.Text("SELECT StatusCd FROM Rentals WHERE RentalID = 1040"));
    }

    [Fact]
    public async Task Late_fees_are_taxed_and_not_discounted()
    {
        Db.Exec("UPDATE Customers SET DiscountPct = 10 WHERE CustomerID = 1");
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, 1041);
        await App.Press(Ui.Return.Complete);
        await App.Press(Ui.Return.InvoiceNow);

        Assert.Equal("Scissor Lift | 1 | $580.00\nLate fee - Scissor Lift | 1 | $29.00", (await App.Table(Ui.Invoicing.Lines)).Text);
        // (580 - 58 + 29) x 6% = 33.06
        Assert.Equal("$580.00 | -$58.00 | $29.00 | $0.00 | $33.06 | $584.06", await Preview());
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal("Rental $580.00 Discount 10% -$58.00 Late fees $29.00 Tax $33.06 Total $584.06 Paid $0.00 Balance $584.06",
            await App.Read(Ui.Invoice.Totals));
        Assert.Equal("INV-6026 | 1041 | 2026-10-19 | 2026-11-18 | O | 580.0000 | 58.0000 | 29.0000 | 0.0000 | 33.0600 | 584.0600 | 0.0000", Newest());
    }

    [Theory]
    [InlineData(1036, "$180.00 | $0.00 | $0.00 | $0.00 | $0.00 | $180.00", "180.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 180.0000")]       // tax exempt
    [InlineData(1037, "$600.30 | $0.00 | $0.00 | $0.00 | $36.02 | $636.32", "600.3000 | 0.0000 | 0.0000 | 0.0000 | 36.0200 | 636.3200")]     // MI 6%
    [InlineData(1038, "$1,140.00 | $0.00 | $0.00 | $0.00 | $82.65 | $1,222.65", "1140.0000 | 0.0000 | 0.0000 | 0.0000 | 82.6500 | 1222.6500")] // OH 7.25%
    [InlineData(1039, "$450.00 | -$45.00 | $0.00 | $0.00 | $28.35 | $433.35", "450.0000 | 45.0000 | 0.0000 | 0.0000 | 28.3500 | 433.3500")]  // IN 7%, 10% off
    public async Task Tax_follows_the_branch_and_the_customer(int rental, string preview, string saved)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoicing, rental);
        Assert.Equal(preview, await Preview());
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal($"INV-6026 | {rental} | 2026-10-19 | 2026-11-18 | O | {saved} | 0.0000", Newest());
    }

    [Fact]
    public async Task Half_cents_of_discount_and_tax_go_up()
    {
        Db.Exec("UPDATE Customers SET DiscountPct = 5 WHERE CustomerID = 6; UPDATE RentalItems SET LineAmt = 100.25 WHERE RentalID = 1036; UPDATE Customers SET TaxExempt = 0 WHERE CustomerID = 24");
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoicing, 1037); // 600.30 x 5% = 30.015
        Assert.Equal("$600.30 | -$30.02 | $0.00 | $0.00 | $34.22 | $604.50", await Preview());
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal("INV-6026 | 1037 | 2026-10-19 | 2026-11-18 | O | 600.3000 | 30.0200 | 0.0000 | 0.0000 | 34.2200 | 604.5000 | 0.0000", Newest());
        await App.Open(Screen.Invoicing, 1036); // 100.25 x 6% = 6.015
        Assert.Equal("$100.25 | $0.00 | $0.00 | $0.00 | $6.02 | $106.27", await Preview());
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal("INV-6027 | 1036 | 2026-10-19 | 2026-11-18 | O | 100.2500 | 0.0000 | 0.0000 | 0.0000 | 6.0200 | 106.2700 | 0.0000", Newest());
    }

    // Ohio's rate went from 7% to 7.25% on 7/1/2025
    [Theory]
    [InlineData("2025-06-30", "$79.80", "2025-07-30", "79.8000 | 1219.8000")]
    [InlineData("2025-07-01", "$82.65", "2025-07-31", "82.6500 | 1222.6500")]
    public async Task Tax_uses_the_rate_on_the_invoice_date(string today, string tax, string due, string saved)
    {
        Db.SetBusinessDate(today);
        await App.SignIn("CTR3");
        await App.Open(Screen.Invoicing, 1038);
        Assert.Equal(tax, await App.Read(Ui.Invoicing.Tax));
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal($"{today} | {due} | {saved}", Db.Text("SELECT TOP 1 InvoiceDate, DueDate, TaxAmt, TotalAmt FROM Invoices ORDER BY InvoiceID DESC"));
    }

    [Fact]
    public async Task Due_date_follows_the_terms_setting()
    {
        Db.Exec("UPDATE AppSettings SET SettingValue = '10' WHERE SettingKey = 'TermsDays'");
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoicing, 1037);
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal("2026-10-29", await App.Read(Ui.Invoice.Due));
    }

    [Fact]
    public async Task The_same_rental_cannot_be_invoiced_twice()
    {
        await App.SignIn("CTR1");
        var other = await Another("CTR2");
        await App.Open(Screen.Invoicing, 1037);
        await other.Open(Screen.Invoicing, 1037);
        await App.Press(Ui.Invoicing.Create);
        await other.Press(Ui.Invoicing.Create);

        Assert.Equal("This rental has already been invoiced.", await other.Error());
        Assert.Equal("1", Db.Text("SELECT COUNT(*) FROM Invoices WHERE RentalID = 1037"));
    }

    [Theory]
    [InlineData(1041, "R-2041")]
    [InlineData(1035, "R-2035")]
    public async Task Only_returned_rentals_can_be_invoiced(int id, string no)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Invoicing, id);
        Assert.Equal($"Rental {no} is not ready to invoice.", await App.Error());
        Assert.False(await App.Shows(Ui.Invoicing.Create));
    }

    [Fact]
    public async Task Damage_added_after_the_preview_is_left_off_the_invoice()
    {
        await App.SignIn("CTR1");
        var other = await Another("CTR2");
        await App.Open(Screen.Invoicing, 1037);
        await other.Open(Screen.Damage, 1037);
        await other.Set(Ui.Damage.Cost, "100");
        await other.Press(Ui.Damage.Add);
        await App.Press(Ui.Invoicing.Create);

        if (IsNew)
        {
            // Question 10: show the new preview, and ask the person to click Create again
            Assert.Equal("The charges have changed. Check them, then click Create Invoice again.", await App.Error());
            Assert.Equal("$600.30 | $0.00 | $0.00 | $115.00 | $36.02 | $751.32", await Preview());
            Assert.Equal("0", Db.Text("SELECT COUNT(*) FROM Invoices WHERE RentalID = 1037"));
            await App.Press(Ui.Invoicing.Create);
        }
        Assert.Equal(Decided("Question 10: include charges added after the preview",
            "INV-6026 | 1037 | 2026-10-19 | 2026-11-18 | O | 600.3000 | 0.0000 | 0.0000 | 0.0000 | 36.0200 | 636.3200 | 0.0000",
            "INV-6026 | 1037 | 2026-10-19 | 2026-11-18 | O | 600.3000 | 0.0000 | 0.0000 | 115.0000 | 36.0200 | 751.3200 | 0.0000"), Newest());
        Assert.Equal("I | 115.0000", Db.Text("SELECT StatusCd, DamageTotal FROM Rentals WHERE RentalID = 1037"));
    }

    [Fact]
    public async Task Invoice_page_shows_what_was_paid_and_credited()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoice, 989);
        Assert.Equal("INV-5989", await App.Read(Ui.Invoice.Number));
        Assert.Equal("Rental $2,440.00 Tax $170.80 Total $2,610.80 Paid $1,305.40 Balance $1,305.40", await App.Read(Ui.Invoice.Totals));
        Assert.Equal("09/18/2026 | $1,280.40 | Card | -", (await App.Table(Ui.Invoice.Payments)).Text);
        Assert.Equal("CM-109 | 09/18/2026 | $25.00 | Late delivery", (await App.Table(Ui.Invoice.Credits)).Text);
    }

    [Theory]
    [InlineData("CTR1", 888, "Print Pay")]
    [InlineData("MGR1", 888, "Print Pay Credit Void Change")]
    [InlineData("ADMIN", 888, "Print Pay Credit Void Change")]
    [InlineData("MGR1", 989, "Print Pay Credit Change")] // partly paid
    [InlineData("MGR1", 1000, "Print Change")]            // paid
    public async Task Invoice_actions_depend_on_the_role_and_status(string who, int id, string shown)
    {
        await App.SignIn(who);
        await App.Open(Screen.Invoice, id);
        var on = new List<string>();
        foreach (var (name, ui) in new[] { ("Print", Ui.Invoice.Print), ("Pay", Ui.Invoice.Pay), ("Credit", Ui.Invoice.Credit), ("Void", Ui.Invoice.Void), ("Change", Ui.Invoice.ChangeDue) })
            if (await App.Shows(ui)) on.Add(name);
        Assert.Equal(shown, string.Join(" ", on));
    }

    [Fact]
    public async Task A_void_invoice_frees_the_rental_to_be_invoiced_again()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Invoice, 888);
        await App.Press(Ui.Invoice.Void);

        Assert.Equal("Invoice voided. The rental can be invoiced again.", await App.Ok());
        Assert.Equal("Void", await App.Read(Ui.Invoice.Status));
        Assert.False(await App.Shows(Ui.Invoice.Void));
        Assert.Equal("V | 1047.3500 | R", Db.Text("SELECT i.StatusCd, i.TotalAmt, r.StatusCd FROM Invoices i JOIN Rentals r ON r.RentalID = i.RentalID WHERE i.InvoiceID = 888"));
        await App.Open(Screen.Invoicing, 897);
        await App.Press(Ui.Invoicing.Create);
        Assert.Equal("INV-6026 | 897 | 2026-10-19 | 2026-11-18 | O | 885.0000 | 0.0000 | 0.0000 | 109.2500 | 53.1000 | 1047.3500 | 0.0000", Newest());
    }

    [Fact]
    public async Task An_invoice_paid_in_the_meantime_cannot_be_voided()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Invoice, 888);
        Db.Exec("EXEC usp_Payment_Insert 888, 1, 'Cash', '', 4");
        await App.Press(Ui.Invoice.Void);
        Assert.Equal("Can't void an invoice with payments.", await App.Error());
        Assert.Equal("O", Db.Text("SELECT StatusCd FROM Invoices WHERE InvoiceID = 888"));
    }

    [Fact]
    public async Task A_manager_can_change_the_due_date_even_on_a_paid_invoice()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Invoice, 1000);
        await App.Set(Ui.Invoice.Due, "2020-01-01");
        await App.Press(Ui.Invoice.ChangeDue);
        Assert.Equal("Due date changed.", await App.Ok());
        Assert.Equal("2020-01-01", Db.Text("SELECT DueDate FROM Invoices WHERE InvoiceID = 1000"));
        await App.Set(Ui.Invoice.Due, "");
        await App.Press(Ui.Invoice.ChangeDue);
        Assert.Equal("Bad date.", await App.Error());
        Assert.Equal("2020-01-01", Db.Text("SELECT DueDate FROM Invoices WHERE InvoiceID = 1000"));
    }

    [Fact]
    public async Task The_discount_label_shows_the_customers_percent_today()
    {
        Db.Exec("UPDATE Customers SET DiscountPct = 2.5 WHERE CustomerID = 50");
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoice, 1003);
        var pct = Decided("Question 21: show the percent the invoice was made with", "2.5", "10");
        Assert.Equal($"Rental $1,950.00 Discount {pct}% -$195.00 Tax $127.24 Total $1,882.24 Paid $0.00 Balance $1,882.24", await App.Read(Ui.Invoice.Totals));
    }

    [Fact]
    public async Task Printed_invoice()
    {
        Db.Exec("UPDATE Rentals SET PONumber = 'PO < 9 & up' WHERE RentalID = 999");
        await App.SignIn("CTR1");
        await App.Open(Screen.InvoicePrint, 989);

        var text = await App.PageText();
        Assert.Contains("RentalTrack Equipment Co.", text);
        Assert.Contains("INVOICE INV-5989", text);
        Assert.Contains("Bill to Quarry Hill Masonry 507 Harbor Ave Millbrook, OH 00111", text);
        Assert.Contains("Date: 09/13/2026 Due: 10/13/2026 Rental: R-1999 PO: PO < 9 & up", text);
        Assert.Equal("Subtotal $2,440.00 Discount $0.00 Tax $170.80 Paid -$1,305.40 Amount due $1,305.40", await App.Read(Ui.Print.Totals));
        var t = await App.Table(Ui.Print.Lines);
        Assert.Equal(["Description", "Qty", "Amount"], t.Headers);
        Assert.Equal((await PrintedLines(989)), t.Text);
        Assert.Equal("2026-10-19", Db.Text("SELECT PrintedDate FROM Invoices WHERE InvoiceID = 989"));

        // Printing again keeps the first date
        Db.SetBusinessDate("2026-10-20");
        await App.Open(Screen.InvoicePrint, 989);
        Assert.Equal("2026-10-19", Db.Text("SELECT PrintedDate FROM Invoices WHERE InvoiceID = 989"));
    }

    private Task<string> PrintedLines(int id) => Task.FromResult(string.Join("\n", Db.Rows(
        $"SELECT Descr, Qty, Amt FROM InvoiceLines WHERE InvoiceID = {id} ORDER BY LineNum").Select(r => $"{r[0]} | {r[1]} | ${r[2]:#,##0.00}")));

    [Fact]
    public async Task A_void_invoice_still_prints_like_any_other()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Invoice, 888);
        await App.Press(Ui.Invoice.Void);
        await App.Open(Screen.InvoicePrint, 888);
        Assert.Equal(Decided("Question 20: print VOID at the top", false, true), (await App.PageText()).Contains("VOID"));
        Assert.Contains("Amount due $1,047.35", await App.PageText());
    }

    [Fact]
    public async Task An_unknown_invoice_goes_to_the_rentals_list()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Invoice, 99999);
        Assert.Equal(Screen.Rentals, App.Where);
    }
}
