using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>The rental page, extending, cancelling, and waiving late fees.</summary>
public class RentalChanges(AppFixture fx) : Scenario(fx)
{
    private string RentalRow(int id) =>
        Db.Text($"SELECT DueDate, StatusCd, RentalAmt, LateFee, DamageTotal FROM Rentals WHERE RentalID = {id}");

    private async Task Return(int id)
    {
        await App.Open(Screen.RentalReturn, id);
        await App.Press(Ui.Return.Complete);
    }

    private static readonly (string Name, string Button)[] Buttons =
    [
        ("Return", Ui.Rental.ReturnButton), ("Extend", Ui.Rental.ExtendButton), ("Damage", Ui.Rental.DamageButton),
        ("Invoice", Ui.Rental.InvoiceButton), ("Waive", Ui.Rental.WaiveButton), ("Cancel", Ui.Rental.CancelButton)
    ];

    private async Task<string> ButtonsShown()
    {
        var shown = new List<string>();
        foreach (var (name, button) in Buttons) if (await App.Shows(button)) shown.Add(name);
        return string.Join(" ", shown);
    }

    [Fact]
    public async Task Rental_page_shows_an_open_rental()
    {
        await App.SignIn("CTR3");
        await App.Open(Screen.Rental, 1042);

        Assert.Equal("R-2042", await App.Read(Ui.Rental.Number));
        Assert.Equal("Lake Builders", await App.Read(Ui.Rental.Customer));
        Assert.Equal("Open", await App.Read(Ui.Rental.Status));
        Assert.Equal("East", await App.Read(Ui.Rental.Branch));
        Assert.Equal("Owen Tasker", await App.Read(Ui.Rental.WrittenBy));
        Assert.Equal("10/08/2026", await App.Read(Ui.Rental.Start));
        Assert.Equal("10/15/2026 4 days late", await App.Read(Ui.Rental.Due));
        Assert.Equal("", await App.Read(Ui.Rental.Returned));
        Assert.Equal("", await App.Read(Ui.Rental.Invoice));
        Assert.Equal("$1,240.00", await App.Read(Ui.Rental.Amount));
        Assert.Equal("$0.00", await App.Read(Ui.Rental.LateFee));
        Assert.Equal("$0.00", await App.Read(Ui.Rental.Damage));
        Assert.Equal("LB-2281", await App.Read(Ui.Rental.Po));
        var t = await App.Table(Ui.Rental.Items);
        Assert.Equal(["Code", "Equipment", "Qty", "Returned", "Daily", "Weekly", "Amount", "Late Fee"], t.Headers);
        Assert.Equal("EM-100 | Excavator | 1 | 0 | $310.00 | $1,240.00 | $1,240.00 | $0.00", t.Text);
        Assert.False((await App.Table(Ui.Rental.Extensions)).Exists);
        Assert.False((await App.Table(Ui.Rental.DamageList)).Exists);
    }

    [Theory]
    [InlineData(1041, "CTR1", "Return Extend Damage Cancel", "Return Extend Damage")] // question 13
    [InlineData(1041, "MGR1", "Return Extend Damage Cancel")]
    [InlineData(1040, "CTR1", "Damage Invoice")]
    [InlineData(1040, "MGR1", "Damage Invoice")] // no late fee to waive
    [InlineData(1035, "MGR1", "")]               // invoiced
    [InlineData(970, "MGR1", "")]                // cancelled
    public async Task Buttons_depend_on_the_status(int id, string who, string buttons, string? newButtons = null)
    {
        buttons = Decided("Question 13: once a rental has started, only managers can cancel it or delete damage charges", buttons, newButtons ?? buttons);
        await App.SignIn(who);
        await App.Open(Screen.Rental, id);
        Assert.Equal(buttons, await ButtonsShown());
    }

    [Fact]
    public async Task An_invoiced_rental_links_to_its_invoice()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1035);
        Assert.Equal("Invoiced", await App.Read(Ui.Rental.Status));
        Assert.Equal("INV-6025", await App.Read(Ui.Rental.Invoice));
        await App.Follow("INV-6025");
        Assert.Equal(Screen.Invoice, App.Where);
        Assert.Equal("INV-6025", await App.Read(Ui.Invoice.Number));
    }

    [Fact]
    public async Task A_rental_due_today_is_not_late()
    {
        Db.SetBusinessDate("2026-10-14");
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1041);
        Assert.Equal("10/14/2026", await App.Read(Ui.Rental.Due));
        Db.SetBusinessDate("2026-10-15");
        await App.Open(Screen.Rental, 1041);
        Assert.Equal("10/14/2026 1 days late", await App.Read(Ui.Rental.Due));
    }

    [Fact]
    public async Task An_unknown_rental_goes_to_the_list()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 99999);
        Assert.Equal(Screen.Rentals, App.Where);
    }

    [Fact]
    public async Task Extending_prices_the_whole_rental_again()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1041);
        await App.Press(Ui.Rental.ExtendButton);
        Assert.Equal("R-2041", await App.Read(Ui.Extend.Number));
        Assert.Equal("Hill Roofing", await App.Read(Ui.Extend.Customer));
        Assert.Equal("10/14/2026", await App.Read(Ui.Extend.CurrentDue));
        await App.Set(Ui.Extend.NewDue, "2026-10-20");
        await App.Set(Ui.Extend.Reason, "Rain");
        await App.Press(Ui.Extend.Save);

        Assert.Equal("Rental extended to 10/20/2026.", await App.Ok());
        Assert.Equal("10/20/2026", await App.Read(Ui.Rental.Due)); // no longer late
        var (shown, saved) = Decided("Question 1: cap the extra days at one week's price", ("$1,450.00", "1450.0000"), ("$1,160.00", "1160.0000"));
        Assert.Equal(shown, await App.Read(Ui.Rental.Amount)); // 13 days
        var t = await App.Table(Ui.Rental.Extensions);
        Assert.Equal(["Date", "From", "To", "By", "Reason"], t.Headers);
        Assert.Equal("10/19/2026 | 10/14/2026 | 10/20/2026 | CTR1 | Rain", t.Text);
        Assert.Equal($"2026-10-20 | O | {saved} | 0.0000 | 0.0000", RentalRow(1041));
        Assert.Equal(saved, Db.Text("SELECT LineAmt FROM RentalItems WHERE RentalID = 1041"));
    }

    // R-2043: Compactor, $66.70 a day and $266.80 a week, out 10/12, due 10/15
    [Theory]
    [InlineData("2026-10-16", "266.8000")]  // 4 days
    [InlineData("2026-10-18", "266.8000")]  // 6 days
    [InlineData("2026-10-19", "266.8000")]  // 7 days
    [InlineData("2026-10-20", "333.5000")]  // 8 days
    [InlineData("2026-10-23", "533.6000")]  // 11 days
    [InlineData("2026-10-24", "600.3000", "533.6000")]  // 12 days. Question 1: cap the extra days at one week's price
    [InlineData("2026-10-25", "667.0000", "533.6000")]  // 13 days. Question 1, the same
    [InlineData("2026-10-26", "533.6000")]  // 14 days
    public async Task Extension_price_by_number_of_days(string due, string amount, string? newAmount = null)
    {
        amount = Decided("Question 1: cap the extra days at one week's price", amount, newAmount ?? amount);
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalExtend, 1043);
        await App.Set(Ui.Extend.NewDue, due);
        await App.Press(Ui.Extend.Save);

        Assert.Equal($"{due} | O | {amount} | 0.0000 | 0.0000", RentalRow(1043));
    }

    [Theory]
    [InlineData("2026-10-14", "New due date must be after the current one.")]
    [InlineData("2026-10-13", "New due date must be after the current one.")]
    [InlineData("", "Enter a valid date.")]
    public async Task New_due_date_has_to_be_later(string due, string error)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.RentalExtend, 1041);
        await App.Set(Ui.Extend.NewDue, due);
        await App.Press(Ui.Extend.Save);

        Assert.Equal(error, await App.Error());
        Assert.Equal("2026-10-14 | O | 580.0000 | 0.0000 | 0.0000", RentalRow(1041));
        Assert.Equal("0", Db.Text("SELECT COUNT(*) FROM RentalExtensions"));
    }

    // Out 10/7/2026, so 1/5/2027 is 90 days
    [Theory]
    [InlineData("CTR1", "2027-01-05", "7830.0000", "7540.0000")] // question 1: cap the extra days at one week's price
    [InlineData("CTR1", "2027-01-06", null)]
    [InlineData("MGR1", "2027-01-06", "7540.0000")]
    public async Task Only_a_manager_can_extend_past_the_longest_rental(string who, string due, string? amount, string? newAmount = null)
    {
        amount = Decided("Question 1: cap the extra days at one week's price", amount, newAmount ?? amount);
        await App.SignIn(who);
        await App.Open(Screen.RentalExtend, 1041);
        await App.Set(Ui.Extend.NewDue, due);
        await App.Press(Ui.Extend.Save);

        if (amount == null)
        {
            Assert.Equal("Only a manager can go past 90 days.", await App.Error());
            Assert.Equal("2026-10-14 | O | 580.0000 | 0.0000 | 0.0000", RentalRow(1041));
        }
        else Assert.Equal($"{due} | O | {amount} | 0.0000 | 0.0000", RentalRow(1041));
    }

    [Fact]
    public async Task Extending_after_a_part_return_charges_for_everything()
    {
        await App.SignIn("CTR3");
        await App.Open(Screen.RentalReturn, 1047); // 2 Light Towers, out 10/13
        await App.SetInRow(Ui.Return.Items, 0, "Returning", "1");
        await App.Press(Ui.Return.Complete);
        await App.Open(Screen.RentalExtend, 1047);
        await App.Set(Ui.Extend.NewDue, "2026-10-28");
        await App.Press(Ui.Extend.Save);

        // 15 days is $900 each, and both are charged
        Assert.Equal("2026-10-28 | O | 1800.0000 | 0.0000 | 0.0000", RentalRow(1047));
    }

    private const string OverLimit = "This extension puts the customer over their credit limit. A manager has to do it.";

    // The old app ignores both. Question 3: the same hold and credit checks as a new rental, and managers can go past them.
    // Hill Roofing uses 1627.35. The extension adds 580.00, so 2207.35 is exactly enough.
    [Theory]
    [InlineData("CTR1", "H", "0", "Customer is on hold. A manager has to extend this rental.")]
    [InlineData("CTR1", "H", "99999", "Customer is on hold. A manager has to extend this rental.")]
    [InlineData("CTR1", "A", "2207.36", null)]
    [InlineData("CTR1", "A", "2207.35", null)]
    [InlineData("CTR1", "A", "2207.34", OverLimit)]
    [InlineData("MGR1", "H", "0", null)]
    public async Task Extending_ignores_the_credit_limit_and_a_hold(string who, string status, string limit, string? newError)
    {
        Db.Exec($"UPDATE Customers SET CreditLimit = {limit}, StatusCd = '{status}' WHERE CustomerID = 1");
        await App.SignIn(who);
        await App.Open(Screen.RentalExtend, 1041);
        await App.Set(Ui.Extend.NewDue, "2026-10-21");
        await App.Press(Ui.Extend.Save);
        var error = Decided("Question 3: check hold and credit, except for managers", null, newError);
        if (error == null) Assert.Equal("2026-10-21 | O | 1160.0000 | 0.0000 | 0.0000", RentalRow(1041));
        else
        {
            Assert.Equal(error, await App.Error());
            Assert.Equal("2026-10-14 | O | 580.0000 | 0.0000 | 0.0000", RentalRow(1041));
            Assert.Equal("0", Db.Text("SELECT COUNT(*) FROM RentalExtensions"));
        }
    }

    [Theory]
    [InlineData(1037)]
    [InlineData(1035)]
    public async Task Only_open_rentals_can_be_extended(int id)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.RentalExtend, id);
        Assert.Equal(Screen.Rental, App.Where);
    }

    [Fact]
    public async Task Cancelling_puts_stock_back_and_clears_the_amount()
    {
        await App.SignIn(Decided("Question 13: once a rental has started, only managers can cancel it or delete damage charges", "CTR1", "MGR1"));
        await App.Open(Screen.Rental, 1048);
        await App.Press(Ui.Rental.CancelButton);

        Assert.Equal("Rental cancelled.", await App.Ok());
        Assert.Equal("Cancelled", await App.Read(Ui.Rental.Status));
        Assert.Equal("$0.00", await App.Read(Ui.Rental.Amount));
        Assert.Equal("", await ButtonsShown());
        Assert.Equal("2026-10-21 | C | 0.0000 | 0.0000 | 0.0000", RentalRow(1048));
        Assert.Equal("1 | 1 | 300.0000\n1 | 1 | 340.0000", Db.Text("SELECT Qty, ReturnedQty, LineAmt FROM RentalItems WHERE RentalID = 1048"));
        Assert.Equal("17 | 1 | 1 | Rental return | 1048 | 2026-10-19\n18 | 1 | 1 | Rental return | 1048 | 2026-10-19", Db.StockLog(2));
        Assert.Equal("null", Db.Text("SELECT ReturnDate FROM Rentals WHERE RentalID = 1048"));
    }

    // R-2048 starts on 10/14 here. Question 13: once a rental has started, only managers can cancel it.
    [Theory]
    [InlineData("2026-10-13", true)]
    [InlineData("2026-10-14", false)]
    public async Task Counter_staff_can_cancel_a_rental_until_it_starts(string today, bool newCan)
    {
        Db.Exec("UPDATE Rentals SET StartDate = '2026-10-14' WHERE RentalID = 1048");
        Db.SetBusinessDate(today);
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1048);
        var can = Decided("Question 13: once a rental has started, only managers can cancel it or delete damage charges", true, newCan);
        Assert.Equal(can, await App.Shows(Ui.Rental.CancelButton));
        if (can) await App.Press(Ui.Rental.CancelButton);
        Assert.Equal(can ? "C" : "O", Db.Text("SELECT StatusCd FROM Rentals WHERE RentalID = 1048"));
    }

    [Fact]
    public async Task A_rental_with_something_back_cannot_be_cancelled()
    {
        await App.SignIn(Decided("Question 13: once a rental has started, only managers can cancel it or delete damage charges", "CTR1", "MGR1"));
        await App.Open(Screen.RentalReturn, 1048);
        await App.SetInRow(Ui.Return.Items, 1, "Back", "off");
        await App.Press(Ui.Return.Complete);
        await App.Open(Screen.Rental, 1048);
        await App.Press(Ui.Rental.CancelButton);

        Assert.Equal("Some equipment is already back. Return the rest instead.", await App.Error());
        Assert.Equal("2026-10-21 | O | 640.0000 | 0.0000 | 0.0000", RentalRow(1048));
    }

    [Fact]
    public async Task Po_and_notes_can_be_changed_even_after_invoicing()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1035);
        await App.Set(Ui.Rental.Po, " NEW-1 ");
        await App.Press(Ui.Rental.SavePo);
        Assert.Equal("Saved.", await App.Ok());
        await App.Set(Ui.Rental.Notes, new string('n', 510));
        await App.Press(Ui.Rental.SaveNotes);
        Assert.Equal("Saved.", await App.Ok());

        Assert.Equal("NEW-1", await App.Read(Ui.Rental.Po));
        Assert.Equal("NEW-1 | 500", Db.Text("SELECT PONumber, LEN(Notes) FROM Rentals WHERE RentalID = 1035"));
    }

    [Fact]
    public async Task Saving_the_po_drops_notes_that_were_not_saved()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Rental, 1041);
        await App.Set(Ui.Rental.Notes, "typed but not saved");
        await App.Set(Ui.Rental.Po, "P1");
        await App.Press(Ui.Rental.SavePo);
        Assert.Equal("", await App.Read(Ui.Rental.Notes));
        Assert.Equal("P1 | null", Db.Text("SELECT PONumber, Notes FROM Rentals WHERE RentalID = 1041"));
    }

    [Fact]
    public async Task A_manager_can_waive_the_late_fee()
    {
        await App.SignIn("MGR1");
        await Return(1041);
        await App.Open(Screen.Rental, 1041);
        Assert.Equal("$29.00", await App.Read(Ui.Rental.LateFee));
        Assert.Equal("Damage Invoice Waive", await ButtonsShown());
        await App.Press(Ui.Rental.WaiveButton);

        Assert.Equal("Late fee waived.", await App.Ok());
        Assert.Equal("$0.00", await App.Read(Ui.Rental.LateFee));
        Assert.Equal("Damage Invoice", await ButtonsShown());
        Assert.Equal("2026-10-14 | R | 580.0000 | 0.0000 | 0.0000", RentalRow(1041));
        Assert.Equal("0.0000", Db.Text("SELECT LateFee FROM RentalItems WHERE RentalID = 1041"));
        Assert.Equal("1 | Late fee of 29.00 waived on R-2041 | 2 | 2026-10-19",
            Db.Text("SELECT TOP 1 CustomerID, NoteText, EnteredBy, EnteredDate FROM CustomerNotes ORDER BY NoteID DESC"));
    }

    [Fact]
    public async Task Counter_staff_cannot_waive_the_late_fee()
    {
        await App.SignIn("CTR1");
        await Return(1041);
        await App.Open(Screen.Rental, 1041);
        Assert.Equal("Damage Invoice", await ButtonsShown());
    }

    [Fact]
    public async Task A_late_fee_cannot_be_waived_while_equipment_is_still_out()
    {
        Db.SetBusinessDate("2026-10-25");
        await App.SignIn("MGR1");
        await App.Open(Screen.RentalReturn, 1047);
        await App.SetInRow(Ui.Return.Items, 0, "Returning", "1");
        await App.Press(Ui.Return.Complete);
        await App.Open(Screen.Rental, 1047);
        Assert.Equal("$15.00", await App.Read(Ui.Rental.LateFee));
        Assert.Equal("Return Extend Damage Cancel", await ButtonsShown());
    }
}
