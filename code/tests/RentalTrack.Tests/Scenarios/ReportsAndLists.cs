using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Home, the rentals list and the five reports.</summary>
public class ReportsAndLists(AppFixture fx) : Scenario(fx)
{
    [Fact]
    public async Task Home_counts_follow_the_branch()
    {
        await App.SignIn("MGR1");
        Assert.Equal("Main Yard", await App.Read(Ui.Home.Branch));
        Assert.Contains("Open rentals 9 Overdue 3 To invoice 3 Open A/R $50,769.44 In shop 1", await App.PageText());
        await App.Choose(Ui.Home.Branch, "All branches");
        Assert.Contains("Open rentals 15 Overdue 5 To invoice 5 Open A/R $50,769.44 In shop 2", await App.PageText());
        await App.Follow("Home");
        Assert.Equal("All branches", await App.Read(Ui.Home.Branch));
        var t = await App.Table(Ui.Home.Due);
        Assert.Equal(["Rental", "Customer", "Phone", "Due", "Days Late"], t.Headers);
        Assert.Equal("R-2041 | Hill Roofing | 555-0101 | 10/14/2026 | 5\nR-2042 | Lake Builders | 555-0102 | 10/15/2026 | 4\nR-2043 | Ada Paving | 555-0103 | 10/15/2026 | 4\n" +
            "R-2044 | Northside Co. | 555-0104 | 10/17/2026 | 2\nR-2045 | Pine Homes | 555-0105 | 10/18/2026 | 1\nR-2046 | Larkspur Landscaping | 555-0114 | 10/20/2026 | -", t.Text);
        Assert.Equal([true, true, true, true, true, false], t.Rows.Select(r => r.Late));
        Assert.Contains("Recent activity 10/19/2026 - Rental R-2055 created", await App.PageText());
    }

    [Fact]
    public async Task Counter_staff_do_not_see_open_receivables_on_home()
    {
        await App.SignIn("CTR1");
        Assert.DoesNotContain("Open A/R", await App.PageText());
    }

    [Fact]
    public async Task Find_on_home()
    {
        await App.SignIn("CTR1");
        await App.Set(Ui.Home.Find, "r-2041");
        await App.Press(Ui.Home.Go);
        Assert.Equal(Screen.Rental, App.Where);
        Assert.Equal("R-2041", await App.Read(Ui.Rental.Number));
        await App.Open(Screen.Home);
        await App.Set(Ui.Home.Find, "R-9999");
        await App.Press(Ui.Home.Go);
        Assert.Equal("Rental not found.", await App.Error());
        await App.Set(Ui.Home.Find, "Hill Roof");
        await App.Press(Ui.Home.Go);
        Assert.Equal("R-2041 | Hill Roofing | 10/14/2026 | O", (await App.Table(Ui.Home.Found)).Line(0));
        await App.Set(Ui.Home.Find, "zzz");
        await App.Press(Ui.Home.Go);
        Assert.Equal("No rentals found. To look up a customer, use Customers.", (await App.Table(Ui.Home.Found)).Note);
    }

    [Fact]
    public async Task Rentals_list_starts_with_open_rentals_and_marks_late_ones()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rentals);
        Assert.Equal("Open", await App.Read(Ui.Rentals.Status));
        var t = await App.Table(Ui.Rentals.RentalList);
        Assert.Equal(["Rental", "Customer", "Equipment", "Due"], t.Headers);
        Assert.Equal(15, t.Rows.Count());
        Assert.Contains("R-2048 | Ironwood Masonry | Concrete Mixer (+1) | Oct 21", t.Text);
        Assert.Equal("R-2041, R-2042, R-2043, R-2044, R-2045", string.Join(", ", t.Rows.Where(r => r.Late).Select(r => r.Cells[0]).Order()));
        await App.PressInRow(Ui.Rentals.RentalList, 0, t.Cell(0, "Rental"));
        Assert.Equal(t.Cell(0, "Rental"), await App.Read(Ui.Rental.Number));
    }

    [Fact]
    public async Task Rentals_list_by_status_search_and_page()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rentals);
        Assert.Equal(["All", "Cancelled", "Invoiced", "Open", "Returned"], await App.Options(Ui.Rentals.Status));
        await App.Choose(Ui.Rentals.Status, "Returned");
        Assert.Equal(5, (await App.Table(Ui.Rentals.RentalList)).Rows.Count());
        await App.Choose(Ui.Rentals.Status, "All");
        var first = await App.Table(Ui.Rentals.RentalList);
        Assert.Equal(20, first.Rows.Count());
        Assert.NotEqual("", first.Pager);
        await App.PressPage(Ui.Rentals.RentalList, "2");
        var second = await App.Table(Ui.Rentals.RentalList);
        Assert.Equal(20, second.Rows.Count());
        Assert.Empty(first.Rows.Select(r => r.Cells[0]).Intersect(second.Rows.Select(r => r.Cells[0])));
        await App.Set(Ui.Rentals.Search, "Hill Roofing");
        await App.Press(Ui.Rentals.Go);
        Assert.All((await App.Table(Ui.Rentals.RentalList)).Rows, r => Assert.Equal("Hill Roofing", r.Cells[1]));
        await App.Set(Ui.Rentals.Search, "zzz");
        await App.Press(Ui.Rentals.Go);
        Assert.Equal("No rentals found.", (await App.Table(Ui.Rentals.RentalList)).Note);
    }

    [Fact]
    public async Task Customer_and_invoice_tabs()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rentals);
        await App.Press(Ui.Rentals.TabInvoices);
        Assert.False(await App.Shows(Ui.Rentals.Status));
        var t = await App.Table(Ui.Rentals.InvoiceList);
        Assert.Equal(["Invoice", "Customer", "Rental", "Date", "Total", "Balance", "Status"], t.Headers);
        Assert.Equal("INV-6025 | Redfield Landscaping | R-2035 | 10/06/2026 | $1,827.71 | $1,827.71 | O", t.Line(0));
        await App.Set(Ui.Rentals.Search, "INV-5888");
        await App.Press(Ui.Rentals.Go);
        Assert.Equal("INV-5888 | Hill Roofing | R-1897 | 06/30/2026 | $1,047.35 | $1,047.35 | O", (await App.Table(Ui.Rentals.InvoiceList)).Text);
        await App.Follow("Rentals"); // the tab is remembered
        Assert.Equal("INV-6025", (await App.Table(Ui.Rentals.InvoiceList)).Cell(0, "Invoice"));
        await App.Press(Ui.Rentals.TabCustomers);
        Assert.Equal("Ada Paving | C103 | Ashford | 555-0103 | A", (await App.Table(Ui.Rentals.CustomerList)).Line(0));
        Assert.Equal(20, (await App.Table(Ui.Rentals.CustomerList)).Rows.Count());
        await App.PressPage(Ui.Rentals.CustomerList, "3");
        Assert.Equal("Tallgrass Masonry", (await App.Table(Ui.Rentals.CustomerList)).Rows[^1].Cells[0]);
    }

    [Fact]
    public async Task Rentals_out_lists_every_line_still_out()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalsOut);
        Assert.Equal("All branches", await App.Read(Ui.RentalsOut.Branch));
        Assert.Equal("18 lines", await App.Read(Ui.RentalsOut.Count));
        var t = await App.Table(Ui.RentalsOut.List);
        Assert.Equal(["Rental", "Customer", "Equipment", "Qty Out", "Start", "Due", "Amount"], t.Headers);
        Assert.Equal("R-2041 | Hill Roofing | Scissor Lift | 1 | 10/07/2026 | 10/14/2026 | $580.00", t.Line(0));
        Assert.Equal("$16,213.60", t.Rows[^1].Cells[6]);
        await App.Choose(Ui.RentalsOut.Branch, "East");
        t = await App.Table(Ui.RentalsOut.List);
        Assert.Equal("3 lines", await App.Read(Ui.RentalsOut.Count));
        Assert.Equal("$2,680.00", t.Rows[^1].Cells[6]);
        await App.Open(Screen.Overdue); // the reports share the branch
        Assert.Equal("East", await App.Read(Ui.Overdue.Branch));
    }

    [Fact]
    public async Task Rentals_out_shows_the_full_amount_after_a_part_return()
    {
        await App.SignIn("CTR3");
        await App.Open(Screen.RentalReturn, 1047);
        await App.SetInRow(Ui.Return.Items, 0, "Returning", "1");
        await App.Press(Ui.Return.Complete);
        await App.Open(Screen.RentalsOut, 2);
        Assert.Contains("R-2047 | Quarry Hill Excavating | Light Tower | 1 | 10/13/2026 | 10/21/2026 | $1,000.00", (await App.Table(Ui.RentalsOut.List)).Text);
    }

    [Fact]
    public async Task Overdue_estimates_the_late_fee()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Overdue);
        var t = await App.Table(Ui.Overdue.List);
        Assert.Equal(["Rental", "Customer", "Phone", "Equipment", "Qty", "Due", "Days Late", "Est. Late Fee"], t.Headers);
        var (compactor, total) = Decided("Question 5: half cents go up", ("$10.00", "$136.50"), ("$10.01", "$136.51"));
        Assert.Equal($"""
            R-2041 | Hill Roofing | 555-0101 | Scissor Lift | 1 | 10/14/2026 | 5 | $29.00
            R-2042 | Lake Builders | 555-0102 | Excavator | 1 | 10/15/2026 | 4 | $93.00
            R-2043 | Ada Paving | 555-0103 | Compactor | 1 | 10/15/2026 | 4 | {compactor}
            R-2044 | Northside Co. | 555-0104 | Generator | 1 | 10/17/2026 | 2 | $4.50
            R-2045 | Pine Homes | 555-0105 | Trencher | 1 | 10/18/2026 | 1 | $0.00
            - | - | - | - | - | - | - | {total}
            """.ReplaceLineEndings("\n"), t.Text);
        Db.SetBusinessDate("2026-10-14");
        await App.Open(Screen.Overdue);
        Assert.Equal("Nothing overdue.", (await App.Table(Ui.Overdue.List)).Note);
    }

    [Fact]
    public async Task Utilization_highlights_equipment_that_is_75_percent_out()
    {
        Db.Exec("""
            UPDATE InventoryStock SET QtyOwned = 20, QtyOnHand = 5 WHERE EquipmentID = 1 AND BranchID = 1;
            UPDATE InventoryStock SET QtyOwned = 0, QtyOnHand = 0 WHERE EquipmentID = 1 AND BranchID > 1;
            UPDATE InventoryStock SET QtyOwned = 1000, QtyOnHand = 251 WHERE EquipmentID = 2 AND BranchID = 1;
            UPDATE InventoryStock SET QtyOwned = 0, QtyOnHand = 0 WHERE EquipmentID = 2 AND BranchID > 1;
            UPDATE InventoryStock SET QtyOwned = 0, QtyOnHand = 0 WHERE EquipmentID = 4;
            """);
        await App.SignIn("CTR1");
        await App.Open(Screen.Utilization);
        Assert.Contains("As of 10/19/2026", await App.PageText());
        var t = await App.Table(Ui.Utilization.List);
        Assert.Equal(["Category", "Equipment", "Owned", "On Hand", "Out or in Shop", "Utilization", "Rentals, 90 days"], t.Headers);
        Assert.StartsWith("Aerial Lifts | Boom Lift 45 ft | 18 | 17 | 1 | 5.6% |", t.Line(0));
        Assert.StartsWith("Aerial Lifts | Push-Around Lift | 0 | 0 | 0 | - |", t.Line(1));
        Assert.StartsWith("Aerial Lifts | Scissor Lift | 20 | 5 | 15 | 75.0% |", t.Line(2));
        Assert.StartsWith("Aerial Lifts | Scissor Lift 32 ft | 1000 | 251 | 749 | 74.9% |", t.Line(3));
        Assert.Equal(["", "", "rgb(255, 244, 204)", ""], t.Rows.Take(4).Select(r => r.Background));
    }

    [Fact]
    public async Task Utilization_counts_rentals_from_the_last_90_days()
    {
        await App.SignIn("CTR1");
        Db.Exec("UPDATE Rentals SET StartDate = '2020-01-01'; UPDATE Rentals SET StartDate = '2026-07-21' WHERE RentalID = 1041; UPDATE Rentals SET StartDate = '2026-07-20' WHERE RentalID = 1055");
        await App.Open(Screen.Utilization);
        var t = await App.Table(Ui.Utilization.List);
        Assert.Equal("1", t.Rows[2].Cells[6]); // R-2041, exactly 90 days
        Assert.Equal("0", t.Rows[3].Cells[6]); // R-2055, 91 days
    }

    [Fact]
    public async Task Revenue_by_month()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Revenue);
        Assert.Equal("2026-10-01", await App.Read(Ui.Revenue.From));
        Assert.Equal("2026-10-19", await App.Read(Ui.Revenue.To));
        var t = await App.Table(Ui.Revenue.List);
        Assert.Equal(["Month", "Invoices", "Rental", "Discount", "Late Fees", "Damage", "Tax", "Total"], t.Headers);
        Assert.Equal("October 2026 | 20 | $38,180.00 | $793.25 | $79.50 | $954.50 | $2,433.51 | $40,854.26\nTotal | $38,180.00 | $793.25 | $79.50 | $954.50 | $2,433.51 | $40,854.26", t.Text);
        await App.Set(Ui.Revenue.From, "2026-08-31");
        await App.Set(Ui.Revenue.To, "2026-10-02");
        await App.Set(Ui.Revenue.Branch, "East");
        await App.Press(Ui.Revenue.Run);
        Assert.Equal("""
            September 2026 | 9 | $19,451.80 | $50.68 | $174.00 | $299.00 | $1,387.67 | $21,261.79
            October 2026 | 1 | $400.00 | $20.00 | $0.00 | $0.00 | $27.55 | $407.55
            Total | $19,851.80 | $70.68 | $174.00 | $299.00 | $1,415.22 | $21,669.34
            """.ReplaceLineEndings("\n"), (await App.Table(Ui.Revenue.List)).Text);
        await App.Open(Screen.Revenue); // the dates and branch are remembered
        Assert.Equal("2026-08-31 2026-10-02 East", $"{await App.Read(Ui.Revenue.From)} {await App.Read(Ui.Revenue.To)} {await App.Read(Ui.Revenue.Branch)}");
        await App.Set(Ui.Revenue.From, "");
        await App.Press(Ui.Revenue.Run);
        Assert.Equal("Enter valid dates.", await App.Error());
    }

    [Fact]
    public async Task Revenue_leaves_out_void_invoices()
    {
        Db.Exec("UPDATE Invoices SET InvoiceDate = '2010-01-05' WHERE InvoiceID IN (888, 1002); UPDATE Invoices SET StatusCd = 'V' WHERE InvoiceID = 1002");
        await App.SignIn("MGR1");
        await App.Open(Screen.Revenue);
        await App.Set(Ui.Revenue.From, "2010-01-05");
        await App.Set(Ui.Revenue.To, "2010-01-05");
        await App.Press(Ui.Revenue.Run);
        Assert.Equal("January 2010 | 1 | $885.00 | $0.00 | $0.00 | $109.25 | $53.10 | $1,047.35\nTotal | $885.00 | $0.00 | $0.00 | $109.25 | $53.10 | $1,047.35",
            (await App.Table(Ui.Revenue.List)).Text);
    }

    // Tallgrass Masonry owes $2,493.75 on INV-5953, due 9/19/2026
    [Theory]
    [InlineData("2026-09-18", "$2,493.75 | $0.00 | $0.00 | $0.00 | $2,493.75")]
    [InlineData("2026-09-19", "$2,493.75 | $0.00 | $0.00 | $0.00 | $2,493.75")]
    [InlineData("2026-09-20", "$0.00 | $2,493.75 | $0.00 | $0.00 | $2,493.75")]
    [InlineData("2026-10-19", "$0.00 | $2,493.75 | $0.00 | $0.00 | $2,493.75")] // 30 days
    [InlineData("2026-10-20", "$0.00 | $0.00 | $2,493.75 | $0.00 | $2,493.75")] // 31
    [InlineData("2026-11-18", "$0.00 | $0.00 | $2,493.75 | $0.00 | $2,493.75")] // 60
    [InlineData("2026-11-19", "$0.00 | $0.00 | $0.00 | $2,493.75 | $2,493.75")] // 61
    public async Task Aging_columns(string asOf, string amounts)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Aging);
        await App.Set(Ui.Aging.AsOf, asOf);
        await App.Press(Ui.Aging.Run);
        var t = await App.Table(Ui.Aging.List);
        Assert.Equal(["Customer", "Current", "1-30", "31-60", "Over 60", "Total"], t.Headers);
        Assert.Contains($"Tallgrass Masonry | {amounts}", t.Text);
        Assert.Equal("$50,769.44", t.Rows[^1].Cells[5]);
    }

    [Fact]
    public async Task Aging_totals_and_detail()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Aging);
        Assert.Equal("2026-10-19", await App.Read(Ui.Aging.AsOf));
        var t = await App.Table(Ui.Aging.List);
        Assert.Equal("Total | $32,919.58 | $7,010.05 | $4,386.78 | $6,453.03 | $50,769.44", t.Line(t.Rows.Count() - 1));
        var i = Array.FindIndex(t.Rows.ToArray(), r => r.Cells[0] == "Copper Ridge Builders");
        Assert.Equal("Copper Ridge Builders | $5,563.75 | $401.25 | $0.00 | $1,484.00 | $7,449.00", t.Line(i));
        await App.PressInRow(Ui.Aging.List, i, "Copper Ridge Builders");
        Assert.Equal("Copper Ridge Builders", await App.Read(Ui.Aging.DetailTitle));
        Assert.Equal("""
            INV-5843 | 06/01/2026 | 07/01/2026 | 110 | $1,484.00
            INV-5979 | 09/08/2026 | 10/08/2026 | 11 | $401.25
            INV-6002 | 10/02/2026 | 11/01/2026 | -13 | $1,574.10
            INV-6004 | 10/05/2026 | 11/04/2026 | -16 | $3,989.65
            """.ReplaceLineEndings("\n"), (await App.Table(Ui.Aging.Detail)).Text);
        await App.Set(Ui.Aging.AsOf, "");
        await App.Press(Ui.Aging.Run);
        Assert.Equal("Enter a valid date.", await App.Error());
    }
}
