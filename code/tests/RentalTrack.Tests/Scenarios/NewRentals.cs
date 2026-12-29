using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Writing a rental: the three steps, the price, stock, holds and credit.</summary>
public class NewRentals(AppFixture fx) : Scenario(fx)
{
    private const string Hill = "Hill Roofing (C101)";    // credit limit 15000, uses 1627.35
    private const string Pine = "Pine Homes (C105)";      // credit limit 25000

    /// <summary>Fills in step 1 and goes to step 2.</summary>
    private async Task Start(RentalApp app, string customer, string start, string due, string? branch = null)
    {
        await app.Open(Screen.RentalNew);
        await app.Choose(Ui.New.Customer, customer);
        if (branch != null) await app.Set(Ui.New.Branch, branch);
        await app.Set(Ui.New.Start, start);
        await app.Set(Ui.New.Due, due);
        await app.Press(Ui.New.Next);
    }

    private static async Task Add(RentalApp app, string equipment, string qty = "1")
    {
        await app.Pick(Ui.Items.Equipment, equipment + " - ");
        await app.Set(Ui.Items.Qty, qty);
        await app.Press(Ui.Items.Add);
    }

    private string Newest() => Db.Text("""
        SELECT TOP 1 RentalNo, CustomerID, BranchID, EmpID, StartDate, DueDate, StatusCd, PONumber, Notes, RentalAmt, CreatedDate
        FROM Rentals ORDER BY RentalID DESC
        """);

    private string NewestItems() => Db.Text("""
        SELECT EquipmentID, Qty, DailyRate, WeeklyRate, LineAmt, LateFee, ReturnedQty FROM RentalItems
        WHERE RentalID = (SELECT MAX(RentalID) FROM Rentals) ORDER BY RentalItemID
        """);

    // Scissor Lift: $145 a day, $580 a week, which is 4 days.
    // The second pair is the new app's price. Question 1: cap the extra days at one week's price.
    [Theory]
    [InlineData(1, "$145.00", "145.0000")]
    [InlineData(3, "$435.00", "435.0000")]
    [InlineData(4, "$580.00", "580.0000")]
    [InlineData(5, "$580.00", "580.0000")]
    [InlineData(6, "$580.00", "580.0000")]
    [InlineData(7, "$580.00", "580.0000")]
    [InlineData(8, "$725.00", "725.0000")]
    [InlineData(11, "$1,160.00", "1160.0000")]
    [InlineData(12, "$1,305.00", "1305.0000", "$1,160.00", "1160.0000")] // was more than two weeks
    [InlineData(13, "$1,450.00", "1450.0000", "$1,160.00", "1160.0000")]
    [InlineData(14, "$1,160.00", "1160.0000")]
    [InlineData(15, "$1,305.00", "1305.0000")]
    [InlineData(20, "$2,030.00", "2030.0000", "$1,740.00", "1740.0000")] // the same as 21
    [InlineData(21, "$1,740.00", "1740.0000")]
    [InlineData(90, "$7,830.00", "7830.0000", "$7,540.00", "7540.0000")] // the longest allowed
    public async Task Price_by_number_of_days(int days, string shown, string saved, string? newShown = null, string? newSaved = null)
    {
        (shown, saved) = Decided("Question 1: cap the extra days at one week's price", (shown, saved), (newShown ?? shown, newSaved ?? saved));
        var due = new DateTime(2026, 10, 19).AddDays(days).ToString("yyyy-MM-dd");
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", due);
        await Add(App, "Scissor Lift");
        var t = await App.Table(Ui.Items.List);
        Assert.Equal($"Scissor Lift | 1 | $145.00 | $580.00 | {shown} | Remove", t.Line(0));
        Assert.Equal(shown, t.Rows[^1].Cells[4]);
        await App.Press(Ui.Items.Next);
        Assert.Equal($"Scissor Lift | 1 | {shown}", (await App.Table(Ui.Confirm.Lines)).Line(0));
        Assert.Contains($"({days} days)", await App.Read(Ui.Confirm.Details));
        await App.Press(Ui.Confirm.Create);

        Assert.Equal("Rental created.", await App.Ok());
        Assert.Equal($"R-2056 | 5 | 1 | 4 | 2026-10-19 | {due} | O | null | null | {saved} | 2026-10-19", Newest());
        Assert.Equal($"1 | 1 | 145.0000 | 580.0000 | {saved} | 0.0000 | 0", NewestItems());
    }

    [Fact]
    public async Task A_rental_with_several_items_adds_up_takes_stock_and_keeps_the_po_and_notes()
    {
        await App.SignIn("CTR2");
        await App.Open(Screen.RentalNew);
        await App.Choose(Ui.New.Customer, Pine);
        await App.Set(Ui.New.Start, "2026-10-20");
        await App.Set(Ui.New.Due, "2026-10-23");
        await App.Set(Ui.New.Po, " PO-77 ");
        await App.Set(Ui.New.Notes, "Gate code 4 & ring bell");
        await App.Press(Ui.New.Next);
        Assert.Equal("Pine Homes, 10/20/2026 to 10/23/2026", await App.Read(Ui.Items.Heading));
        Assert.Equal("No equipment added yet.", (await App.Table(Ui.Items.List)).Note);
        var compactors = Db.Stock(9, 1);
        await Add(App, "Compactor", "3");
        await Add(App, "Generator", "1");
        Assert.Equal("Compactor | 3 | $66.70 | $266.80 | $600.30 | Remove\nGenerator | 1 | $90.00 | $360.00 | $270.00 | Remove\n- | - | - | - | $870.30 | -",
            (await App.Table(Ui.Items.List)).Text);
        await App.Press(Ui.Items.Next);
        Assert.Equal("Customer Pine Homes Dates 10/20/2026 to 10/23/2026 (3 days) PO PO-77", await App.Read(Ui.Confirm.Details));
        Assert.Equal("Compactor | 3 | $600.30\nGenerator | 1 | $270.00\nTotal before tax | $870.30", (await App.Table(Ui.Confirm.Lines)).Text);
        await App.Press(Ui.Confirm.Create);

        Assert.Equal(Screen.Rental, App.Where);
        Assert.Equal("R-2056", await App.Read(Ui.Rental.Number));
        Assert.Equal("Priti Nandakar", await App.Read(Ui.Rental.WrittenBy));
        Assert.Equal("R-2056 | 5 | 1 | 5 | 2026-10-20 | 2026-10-23 | O | PO-77 | Gate code 4 & ring bell | 870.3000 | 2026-10-19", Newest());
        Assert.Equal("9 | 3 | 66.7000 | 266.8000 | 600.3000 | 0.0000 | 0\n12 | 1 | 90.0000 | 360.0000 | 270.0000 | 0.0000 | 0", NewestItems());
        Assert.Equal("7 | 5", compactors);
        Assert.Equal("7 | 2", Db.Stock(9, 1));
        Assert.Equal("9 | 1 | -3 | Rental out | 1056 | 2026-10-19\n12 | 1 | -1 | Rental out | 1056 | 2026-10-19", Db.StockLog(2));
    }

    [Fact]
    public async Task Step_one_starts_with_today_tomorrow_and_the_users_branch()
    {
        await App.SignIn("CTR3");
        await App.Open(Screen.RentalNew);

        Assert.Equal("-- select --", await App.Read(Ui.New.Customer));
        Assert.Equal("", await App.Read(Ui.New.Credit));
        Assert.Equal("East", await App.Read(Ui.New.Branch));
        Assert.Equal("2026-10-19", await App.Read(Ui.New.Start));
        Assert.Equal("2026-10-20", await App.Read(Ui.New.Due));
    }

    [Theory]
    [InlineData("2026-10-19", "2026-10-19", "Due date must be after start date.")]
    [InlineData("2026-10-19", "2026-10-18", "Due date must be after start date.")]
    [InlineData("2026-10-19", "2027-01-18", "Rental is longer than the maximum of 90 days.")] // 91 days
    [InlineData("", "2026-10-20", "Enter valid dates.")]
    [InlineData("2026-10-19", "", "Enter valid dates.")]
    public async Task Dates_are_checked_for_managers_too(string start, string due, string error)
    {
        await App.SignIn("MGR1");
        await Start(App, Pine, start, due);

        Assert.Equal(Screen.RentalNew, App.Where);
        Assert.Equal(error, await App.Error());
    }

    [Fact]
    public async Task The_longest_rental_follows_the_setting()
    {
        Db.Exec("UPDATE AppSettings SET SettingValue = '10' WHERE SettingKey = 'MaxRentalDays'");
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-30");
        Assert.Equal("Rental is longer than the maximum of 10 days.", await App.Error());
        await App.Set(Ui.New.Due, "2026-10-29");
        await App.Press(Ui.New.Next);
        Assert.Equal(Screen.RentalItems, App.Where);
    }

    [Fact]
    public async Task A_customer_has_to_be_picked()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalNew);
        await App.Press(Ui.New.Next);

        Assert.Equal("Select a customer.", await App.Error());
    }

    [Fact]
    public async Task The_start_date_can_be_in_the_past()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-01", "2026-10-05");
        await Add(App, "Generator");
        await App.Press(Ui.Items.Next);
        Assert.Equal(Decided("Question 28: warn when the start date isn't today, but allow it", false, true),
            (await App.PageText()).Contains("Check the start date. 10/01/2026 isn't today."));
        await App.Press(Ui.Confirm.Create);

        Assert.Equal("R-2056 | 5 | 1 | 4 | 2026-10-01 | 2026-10-05 | O | null | null | 360.0000 | 2026-10-19", Newest());
        Assert.Equal("10/05/2026 14 days late", await App.Read(Ui.Rental.Due));
    }

    // Question 28: warn when the start date isn't today. The old app never warns.
    [Theory]
    [InlineData("2026-10-19", false)]
    [InlineData("2026-10-18", true)]
    [InlineData("2026-10-20", true)]
    public async Task A_start_date_other_than_today_gets_a_warning(string start, bool newWarns)
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, start, "2026-10-22");
        await Add(App, "Generator");
        await App.Press(Ui.Items.Next);
        Assert.Equal(Decided("Question 28: warn, don't block", false, newWarns), (await App.PageText()).Contains("Check the start date."));
        await App.Press(Ui.Confirm.Create);
        Assert.Equal("Rental created.", await App.Ok());
    }

    [Fact]
    public async Task A_customer_on_hold_needs_a_manager()
    {
        Db.Exec("UPDATE Customers SET StatusCd = 'H' WHERE CustomerID = 5");
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20");
        Assert.Equal(Screen.RentalNew, App.Where);
        Assert.Equal("Customer is on hold. A manager has to write this rental.", await App.Error());
        Assert.Equal("Credit used $1,685.25 of $25,000.00 ON HOLD", await App.Read(Ui.New.Credit));

        var manager = await Another("MGR1");
        await Start(manager, Pine, "2026-10-19", "2026-10-20");
        Assert.Equal(Screen.RentalItems, manager.Where);
        await Add(manager, "Generator");
        await manager.Press(Ui.Items.Next);
        await manager.Press(Ui.Confirm.Create);
        Assert.Equal("Rental created.", await manager.Ok());
    }

    [Fact]
    public async Task Credit_used_is_open_invoices_plus_rentals_not_invoiced_yet()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalNew);
        await App.Choose(Ui.New.Customer, Hill); // INV-5888 1047.35 and R-2041 580.00
        Assert.Equal("Credit used $1,627.35 of $15,000.00", await App.Read(Ui.New.Credit));
        await App.Choose(Ui.New.Customer, "Marlow Excavating (C132)"); // R-2038 1140 and R-2040 540 + 138 damage
        Assert.Equal("Credit used $1,818.00 of $15,000.00", await App.Read(Ui.New.Credit));
        await App.Choose(Ui.New.Customer, "-- select --");
        Assert.Equal("", await App.Read(Ui.New.Credit));
    }

    // Hill Roofing uses 1627.35 and the rental is 145.00, so 1772.35 is exactly enough.
    [Theory]
    [InlineData("CTR1", "1772.36", true)]
    [InlineData("CTR1", "1772.35", true)]
    [InlineData("CTR1", "1772.34", false)]
    [InlineData("MGR1", "1772.34", true)]
    [InlineData("ADMIN", "0", true)]
    public async Task Counter_staff_cannot_go_over_the_credit_limit(string who, string limit, bool allowed)
    {
        Db.Exec($"UPDATE Customers SET CreditLimit = {limit} WHERE CustomerID = 1");
        await App.SignIn(who);
        await Start(App, Hill, "2026-10-19", "2026-10-20");
        await Add(App, "Scissor Lift");
        await App.Press(Ui.Items.Next);
        await App.Press(Ui.Confirm.Create);

        if (allowed)
        {
            Assert.Equal("Rental created.", await App.Ok());
            Assert.Equal("7 | 4", Db.Stock(1, 1));
        }
        else
        {
            Assert.Equal(Screen.RentalConfirm, App.Where);
            Assert.Equal("This rental puts the customer over their credit limit. A manager has to write it.", await App.Error());
            Assert.Equal(1055, Db.Rows("SELECT MAX(RentalID) FROM Rentals")[0][0]);
            Assert.Equal("7 | 5", Db.Stock(1, 1));
        }
    }

    [Fact]
    public async Task You_can_add_up_to_what_is_on_hand_counting_what_is_already_on_the_rental()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20"); // Main Yard has 5 Scissor Lifts on hand
        Assert.Contains("Scissor Lift - $145.00/day (5 avail)", await App.Options(Ui.Items.Equipment));
        await Add(App, "Scissor Lift", "6");
        Assert.Equal("Only 5 available.", await App.Error());
        await Add(App, "Scissor Lift", "3");
        Assert.Equal("", await App.Error());
        await Add(App, "Scissor Lift", "3");
        Assert.Equal("Only 5 available.", await App.Error());
        await Add(App, "Scissor Lift", "2");
        Assert.Equal("Scissor Lift | 5 | $145.00 | $580.00 | $725.00 | Remove", (await App.Table(Ui.Items.List)).Line(0));
        await App.Press(Ui.Items.Next);
        await App.Press(Ui.Confirm.Create);
        Assert.Equal("7 | 0", Db.Stock(1, 1));

        await Start(App, Pine, "2026-10-19", "2026-10-20");
        Assert.Contains("Scissor Lift - $145.00/day (0 avail)", await App.Options(Ui.Items.Equipment));
        await Add(App, "Scissor Lift");
        Assert.Equal("Only 0 available.", await App.Error());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("")]
    [InlineData("x")]
    public async Task Quantity_has_to_be_a_whole_number_from_one(string qty)
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20");
        await Add(App, "Scissor Lift", qty);

        Assert.Equal("Enter a quantity.", await App.Error());
        Assert.Equal("No equipment added yet.", (await App.Table(Ui.Items.List)).Note);
    }

    [Fact]
    public async Task At_least_one_item_is_needed_and_items_can_be_removed()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20");
        await App.Press(Ui.Items.Next);
        Assert.Equal("Add at least one piece of equipment.", await App.Error());
        await Add(App, "Scissor Lift");
        await Add(App, "Generator");
        await App.PressInRow(Ui.Items.List, 0, "Remove");
        Assert.Equal("Generator | 1 | $90.00 | $360.00 | $90.00 | Remove\n- | - | - | - | $90.00 | -", (await App.Table(Ui.Items.List)).Text);
        await App.PressInRow(Ui.Items.List, 0, "Remove");
        Assert.Equal("No equipment added yet.", (await App.Table(Ui.Items.List)).Note);
    }

    [Fact]
    public async Task The_category_list_narrows_the_equipment_and_inactive_equipment_is_left_out()
    {
        Db.Exec("UPDATE Equipment SET IsActive = 0 WHERE EquipmentID = 21");
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20");
        Assert.Equal(23, (await App.Options(Ui.Items.Equipment)).Length);
        Assert.Equal("All categories, Aerial Lifts, Compaction, Concrete, Earthmoving, Light Towers, Power, Pumps, Trenching",
            string.Join(", ", await App.Options(Ui.Items.Category)));
        await App.Choose(Ui.Items.Category, "Pumps");
        Assert.Equal(["Trash Pump 3 in - $60.00/day (8 avail)", "Trash Pump 6 in - $150.00/day (10 avail)"], await App.Options(Ui.Items.Equipment));
    }

    [Fact]
    public async Task Going_back_keeps_everything_and_new_dates_change_the_price()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalNew);
        await App.Choose(Ui.New.Customer, Pine);
        await App.Set(Ui.New.Due, "2026-10-21");
        await App.Set(Ui.New.Po, "A1");
        await App.Set(Ui.New.Notes, "Note");
        await App.Press(Ui.New.Next);
        await Add(App, "Scissor Lift");
        await App.Press(Ui.Items.Next);
        await App.Press(Ui.Confirm.Back);
        Assert.Equal(Screen.RentalItems, App.Where);
        await App.Press(Ui.Items.Back);
        Assert.Equal(Pine, await App.Read(Ui.New.Customer));
        Assert.Equal("2026-10-21", await App.Read(Ui.New.Due));
        Assert.Equal("A1", await App.Read(Ui.New.Po));
        Assert.Equal("Note", await App.Read(Ui.New.Notes));
        await App.Set(Ui.New.Due, "2026-10-22");
        await App.Press(Ui.New.Next);
        Assert.Equal("Scissor Lift | 1 | $145.00 | $580.00 | $435.00 | Remove", (await App.Table(Ui.Items.List)).Line(0));
    }

    [Fact]
    public async Task Changing_the_branch_empties_the_list()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20");
        await Add(App, "Scissor Lift");
        await App.Press(Ui.Items.Back);
        await App.Set(Ui.New.Branch, "South");
        await App.Press(Ui.New.Next);

        Assert.Equal("No equipment added yet.", (await App.Table(Ui.Items.List)).Note);
        await Add(App, "Scissor Lift");
        await App.Press(Ui.Items.Next);
        await App.Press(Ui.Confirm.Create);
        Assert.Equal("R-2056 | 5 | 3 | 4 | 2026-10-19 | 2026-10-20 | O | null | null | 145.0000 | 2026-10-19", Newest());
    }

    [Fact]
    public async Task Starting_again_from_the_menu_forgets_the_unsaved_rental()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-25");
        await Add(App, "Scissor Lift");
        await App.Follow("New Rental");

        Assert.Equal("2026-10-20", await App.Read(Ui.New.Due));
        Assert.Equal(Pine, await App.Read(Ui.New.Customer)); // the last customer is remembered
        await App.Press(Ui.New.Next);
        Assert.Equal("No equipment added yet.", (await App.Table(Ui.Items.List)).Note);
    }

    [Fact]
    public async Task Steps_two_and_three_need_step_one_first()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalItems);
        Assert.Equal(Screen.RentalNew, App.Where);
        await App.Open(Screen.RentalConfirm);
        Assert.Equal(Screen.RentalNew, App.Where);
    }

    [Fact]
    public async Task Stock_is_checked_again_when_saving()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-20");
        await Add(App, "Scissor Lift", "5");
        await App.Press(Ui.Items.Next);
        Db.Exec("UPDATE InventoryStock SET QtyOnHand = 4 WHERE EquipmentID = 1 AND BranchID = 1");
        await App.Press(Ui.Confirm.Create);

        Assert.Equal("Scissor Lift is no longer available.", await App.Error());
        Assert.Equal(1055, Db.Rows("SELECT MAX(RentalID) FROM Rentals")[0][0]);
    }

    [Fact]
    public async Task The_rate_is_the_one_from_when_the_item_was_added()
    {
        await App.SignIn("CTR1");
        await Start(App, Pine, "2026-10-19", "2026-10-21");
        await Add(App, "Scissor Lift");
        Db.Exec("UPDATE Equipment SET DailyRate = 200, WeeklyRate = 800 WHERE EquipmentID = 1");
        await App.Press(Ui.Items.Next);
        await App.Press(Ui.Confirm.Create);

        Assert.Equal("1 | 1 | 145.0000 | 580.0000 | 290.0000 | 0.0000 | 0", NewestItems());
    }
}
