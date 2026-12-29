using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Equipment, categories and rates, adjusting and moving stock, and the shop.</summary>
public class EquipmentAndStock(AppFixture fx) : Scenario(fx)
{
    private string Eq(int id) => Db.Text($"SELECT EquipCode, Descr, CategoryID, DailyRate, WeeklyRate, ReplacementValue, IsActive FROM Equipment WHERE EquipmentID = {id}");

    [Fact]
    public async Task Equipment_list_and_search()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.EquipmentList);
        var t = await App.Table(Ui.EquipmentList.List);
        Assert.Equal(["Code", "Description", "Category", "Daily", "Weekly", "Owned", "On Hand"], t.Headers);
        Assert.Equal(24, t.Rows.Count());
        Assert.Equal("AL-200 | Boom Lift 45 ft | Aerial Lifts | $285.00 | $1,140.00 | 18 | 17", t.Line(0));
        await App.Set(Ui.EquipmentList.Category, "Aerial Lifts");
        await App.Set(Ui.EquipmentList.Find, "scissor");
        await App.Press(Ui.EquipmentList.Go);
        Assert.Equal("AL-100 | Scissor Lift | Aerial Lifts | $145.00 | $580.00 | 18 | 16\nAL-110 | Scissor Lift 32 ft | Aerial Lifts | $190.00 | $760.00 | 27 | 26",
            (await App.Table(Ui.EquipmentList.List)).Text);
        await App.Set(Ui.EquipmentList.Find, "AL-1");
        await App.Press(Ui.EquipmentList.Go);
        Assert.Equal(2, (await App.Table(Ui.EquipmentList.List)).Rows.Count());
        await App.Set(Ui.EquipmentList.Find, "zzz");
        await App.Press(Ui.EquipmentList.Go);
        Assert.Equal("No equipment found.", (await App.Table(Ui.EquipmentList.List)).Note);
    }

    [Fact]
    public async Task Equipment_can_be_deactivated_and_reactivated_unless_it_is_on_an_open_rental()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.EquipmentList);
        await App.Set(Ui.EquipmentList.Find, "AL-");
        await App.Press(Ui.EquipmentList.Go);
        Assert.Equal("Boom Lift 45 ft, Push-Around Lift, Scissor Lift, Scissor Lift 32 ft",
            string.Join(", ", (await App.Table(Ui.EquipmentList.List)).Rows.Select(r => r.Cells[1])));
        await App.PressInRow(Ui.EquipmentList.List, 0, "Deactivate");
        Assert.Equal("Equipment is out on a rental.", await App.Error());
        Assert.Equal("1", Db.Text("SELECT IsActive FROM Equipment WHERE EquipmentID = 3"));
        await App.PressInRow(Ui.EquipmentList.List, 1, "Deactivate");
        Assert.Equal("0", Db.Text("SELECT IsActive FROM Equipment WHERE EquipmentID = 4"));
        Assert.Equal(3, (await App.Table(Ui.EquipmentList.List)).Rows.Count());
        await App.Set(Ui.EquipmentList.Inactive, "on");
        await App.Press(Ui.EquipmentList.Go);
        var t = await App.Table(Ui.EquipmentList.List);
        Assert.EndsWith("Reactivate", t.Line(1));
        await App.PressInRow(Ui.EquipmentList.List, 1, "Reactivate");
        Assert.Equal("1", Db.Text("SELECT IsActive FROM Equipment WHERE EquipmentID = 4"));
        Assert.EndsWith("Deactivate", (await App.Table(Ui.EquipmentList.List)).Line(1));
    }

    [Fact]
    public async Task Adding_equipment_starts_from_the_categorys_rates_with_no_stock()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Equipment);
        Assert.Equal("Add Equipment", await App.Read(Ui.Equipment.Title));
        Assert.Equal("145.00", await App.Read(Ui.Equipment.Daily));
        await App.Choose(Ui.Equipment.Category, "Pumps");
        Assert.Equal("60.00", await App.Read(Ui.Equipment.Daily));
        Assert.Equal("240.00", await App.Read(Ui.Equipment.Weekly));
        await App.Set(Ui.Equipment.Code, " PM-300 ");
        await App.Set(Ui.Equipment.Descr, "Mud Pump");
        await App.Press(Ui.Equipment.Save);
        Assert.Equal("Rates and replacement value must be numbers.", await App.Error());
        await App.Set(Ui.Equipment.Replacement, "3,200.50");
        await App.Press(Ui.Equipment.Save);

        Assert.Equal("Saved.", await App.Ok());
        Assert.Equal("Mud Pump", await App.Read(Ui.Equipment.Title));
        Assert.Equal("East | 0 | 0\nMain Yard | 0 | 0\nSouth | 0 | 0", (await App.Table(Ui.Equipment.Stock)).Text);
        Assert.Equal("None.", (await App.Table(Ui.Equipment.History)).Note);
        Assert.Equal("PM-300 | Mud Pump | 7 | 60.0000 | 240.0000 | 3200.5000 | 1", Eq(25));
        await App.Press(Ui.Equipment.Save); // the same one again
        Assert.Equal("25", Db.Text("SELECT COUNT(*) FROM Equipment"));
    }

    // AL-100 is the Scissor Lift. The old app saves it twice.
    [Theory]
    [InlineData(0, "AL-100")]
    [InlineData(0, " al-100 ")]
    [InlineData(2, "AL-100")]
    public async Task Two_pieces_of_equipment_with_the_same_code(int id, string code)
    {
        Db.Exec("UPDATE Equipment SET IsActive = 0 WHERE EquipmentID = 1"); // inactive ones count too
        await App.SignIn("MGR1");
        await App.Open(Screen.Equipment, id);
        await App.Set(Ui.Equipment.Code, code);
        await App.Set(Ui.Equipment.Descr, "Copy");
        await App.Set(Ui.Equipment.Replacement, "100");
        await App.Press(Ui.Equipment.Save);
        const string decision = "Question 29: refuse a code that's already used";
        Assert.Equal(Decided(decision, "", "That code is already used."), await App.Error());
        Assert.Equal(Decided(decision, "2", "1"), Db.Text("SELECT COUNT(*) FROM Equipment WHERE EquipCode = 'AL-100'"));
    }

    [Theory]
    [InlineData("Daily", "-1", "145.0000 | 580.0000 | 0.0500")]
    [InlineData("Weekly", "-1", "145.0000 | 580.0000 | 0.0500")]
    [InlineData("Late Fee %", "-1", "145.0000 | 580.0000 | 0.0500")]
    [InlineData("Late Fee %", "0", null)]
    public async Task Negative_category_rates(string box, string value, string? newKeeps)
    {
        const string sql = "SELECT DefDailyRate, DefWeeklyRate, LateFeePct FROM EquipmentCategories WHERE CategoryID = 1";
        Assert.Equal("145.0000 | 580.0000 | 0.0500", Db.Text(sql));
        await App.SignIn("MGR1");
        await App.Open(Screen.Categories);
        await App.PressInRow(Ui.Categories.List, 0, "Edit");
        await App.SetInRow(Ui.Categories.List, 0, box, value);
        await App.PressInRow(Ui.Categories.List, 0, "Update");
        const string decision = "Question 19: refuse negative numbers";
        var refused = Decided(decision, false, newKeeps != null);
        Assert.Equal(refused ? "Rates and late fee can't be negative." : "", await App.Error());
        if (refused) Assert.Equal(newKeeps, Db.Text(sql));
        else Assert.NotEqual("145.0000 | 580.0000 | 0.0500", Db.Text(sql));
    }

    [Fact]
    public async Task Editing_equipment()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Equipment, 1);
        Assert.Equal("Scissor Lift", await App.Read(Ui.Equipment.Title));
        Assert.Equal("East | 6 | 6\nMain Yard | 7 | 5\nSouth | 5 | 5", (await App.Table(Ui.Equipment.Stock)).Text);
        Assert.Equal("10/12/2026 | - | Annual inspection | $0.00", (await App.Table(Ui.Equipment.History)).Text);
        await App.Choose(Ui.Equipment.Category, "Pumps"); // the rates stay when it isn't new
        Assert.Equal("145.00", await App.Read(Ui.Equipment.Daily));
        await App.Set(Ui.Equipment.Daily, "150");
        await App.Press(Ui.Equipment.Save);
        Assert.Equal("Saved.", await App.Ok());
        Assert.Equal("AL-100 | Scissor Lift | 7 | 150.0000 | 580.0000 | 14500.0000 | 1", Eq(1));
        await App.Set(Ui.Equipment.Code, " ");
        await App.Press(Ui.Equipment.Save);
        Assert.Equal("Code and description are required.", await App.Error());
        Assert.Equal("AL-100 | Scissor Lift | 7 | 150.0000 | 580.0000 | 14500.0000 | 1", Eq(1));
    }

    [Fact]
    public async Task Counter_staff_can_look_but_not_change_equipment()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Equipment, 1);
        Assert.Equal("AL-100", await App.Read(Ui.Equipment.Code));
        Assert.False(await App.Enabled(Ui.Equipment.Code));
        Assert.False(await App.Enabled(Ui.Equipment.Daily));
        Assert.False(await App.Shows(Ui.Equipment.Save));
        foreach (var s in new[] { Screen.Equipment, Screen.Categories, Screen.Inventory })
        {
            await App.Open(s);
            Assert.Equal(Screen.EquipmentList, App.Where);
        }
    }

    [Fact]
    public async Task Category_rates_can_be_changed_and_applied_to_active_equipment()
    {
        Db.Exec("UPDATE Equipment SET IsActive = 0 WHERE EquipmentID = 23");
        await App.SignIn("MGR1");
        await App.Open(Screen.Categories);
        Assert.StartsWith("Light Towers | 100.00 | 400.00 | 5 |", (await App.Table(Ui.Categories.List)).Line(4));
        await App.PressInRow(Ui.Categories.List, 4, "Edit");
        await App.SetInRow(Ui.Categories.List, 4, "Daily", "110");
        await App.SetInRow(Ui.Categories.List, 4, "Weekly", "x");
        await App.PressInRow(Ui.Categories.List, 4, "Update");
        Assert.Equal("Rates must be numbers.", await App.Error());
        await App.SetInRow(Ui.Categories.List, 4, "Weekly", "440");
        await App.SetInRow(Ui.Categories.List, 4, "Late Fee %", "7.5");
        await App.PressInRow(Ui.Categories.List, 4, "Update");
        Assert.StartsWith("Light Towers | 110.00 | 440.00 | 7.5 |", (await App.Table(Ui.Categories.List)).Line(4));
        Assert.Equal("Light Towers | 110.0000 | 440.0000 | 0.0750", Db.Text("SELECT CatName, DefDailyRate, DefWeeklyRate, LateFeePct FROM EquipmentCategories WHERE CategoryID = 8"));
        Assert.Equal("LT-110 | LED Light Tower | 8 | 120.0000 | 480.0000 | 13400.0000 | 1", Eq(24)); // not until they're applied
        await App.PressInRow(Ui.Categories.List, 4, "Apply rates to equipment");
        Assert.Equal("Rates applied.", await App.Error());
        Assert.Equal("LT-110 | LED Light Tower | 8 | 110.0000 | 440.0000 | 13400.0000 | 1", Eq(24));
        Assert.Equal("LT-100 | Light Tower | 8 | 100.0000 | 400.0000 | 9800.0000 | 0", Eq(23));
        Assert.Equal("100.0000", Db.Text("SELECT DailyRate FROM RentalItems WHERE RentalID = 1047")); // open rentals keep their rate
    }

    [Fact]
    public async Task Categories_can_be_added_and_deleted_when_empty()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Categories);
        Assert.Equal("5", await App.Read(Ui.Categories.LateFee));
        await App.Set(Ui.Categories.Name, "Attachments");
        await App.Set(Ui.Categories.Daily, "20");
        await App.Press(Ui.Categories.Add);
        Assert.Equal("Fill in every field.", await App.Error());
        await App.Set(Ui.Categories.Weekly, "80");
        await App.Press(Ui.Categories.Add);
        Assert.Equal("Attachments | 20.0000 | 80.0000 | 0.0500", Db.Text("SELECT CatName, DefDailyRate, DefWeeklyRate, LateFeePct FROM EquipmentCategories WHERE CategoryID = 9"));
        Assert.StartsWith("Attachments | 20.00 | 80.00 | 5 |", (await App.Table(Ui.Categories.List)).Line(1));
        await App.PressInRow(Ui.Categories.List, 1, "Delete");
        Assert.Equal("8", Db.Text("SELECT COUNT(*) FROM EquipmentCategories"));
        await App.PressInRow(Ui.Categories.List, 1, "Delete"); // Compaction
        Assert.Equal("Category has equipment in it.", await App.Error());
        Assert.Equal("8", Db.Text("SELECT COUNT(*) FROM EquipmentCategories"));
    }

    // Main Yard owns 7 Scissor Lifts and has 5 on hand
    [Theory]
    [InlineData("3", "Found", null, "10 | 8")]
    [InlineData("-5", "Sold", null, "2 | 0")]
    [InlineData("-6", "Sold", "That would take stock below zero.", "7 | 5")]
    [InlineData("0", "None", "Enter a change and a reason.", "7 | 5")]
    [InlineData("1.5", "Half", "Enter a change and a reason.", "7 | 5")]
    [InlineData("1", " ", "Enter a change and a reason.", "7 | 5")]
    public async Task Adjusting_stock(string change, string reason, string? error, string after)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Inventory);
        Assert.Equal("AL-100 Scissor Lift", await App.Read(Ui.Inventory.Equipment));
        await App.Set(Ui.Inventory.Change, change);
        await App.Set(Ui.Inventory.Reason, reason);
        await App.Press(Ui.Inventory.Adjust);

        Assert.Equal(error ?? "", await App.Error());
        Assert.Equal(error == null ? "Adjusted." : "", await App.Ok());
        Assert.Equal(after, Db.Stock(1, 1));
        if (error == null)
        {
            Assert.Equal($"1 | 1 | {change} | {reason} | null | 2026-10-19", Db.StockLog());
            Assert.Equal($"10/19/2026 | Main Yard | {change} | {reason} | -", (await App.Table(Ui.Inventory.Log)).Line(0));
        }
    }

    [Theory]
    [InlineData("5", "South", null, "2 | 0", "10 | 10")]
    [InlineData("6", "South", "Not enough on hand.", "7 | 5", "5 | 5")]
    [InlineData("0", "South", "Enter a quantity and two different branches.", "7 | 5", "5 | 5")]
    [InlineData("1", "Main Yard", "Enter a quantity and two different branches.", "7 | 5", "5 | 5")]
    public async Task Moving_stock_between_branches(string qty, string to, string? error, string main, string south)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Inventory);
        await App.Set(Ui.Inventory.From, "Main Yard");
        await App.Set(Ui.Inventory.To, to);
        await App.Set(Ui.Inventory.Qty, qty);
        await App.Press(Ui.Inventory.Transfer);

        Assert.Equal(error ?? "", await App.Error());
        Assert.Equal(error == null ? "Transferred." : "", await App.Ok());
        Assert.Equal(main, Db.Stock(1, 1));
        Assert.Equal(south, Db.Stock(1, 3));
        if (error == null) Assert.Equal("1 | 1 | -5 | Transfer out | null | 2026-10-19\n1 | 3 | 5 | Transfer in | null | 2026-10-19", Db.StockLog(2));
    }

    [Fact]
    public async Task Picking_equipment_shows_its_stock_and_changes()
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Inventory);
        await App.Choose(Ui.Inventory.Equipment, "LT-100 Light Tower");
        Assert.Equal("East | 6 | 4\nMain Yard | 7 | 7\nSouth | 5 | 5", (await App.Table(Ui.Inventory.Stock)).Text);
        var log = await App.Table(Ui.Inventory.Log);
        Assert.Equal(30, log.Rows.Count());
        Assert.Equal("10/13/2026 | East | -2 | Rental out | R-2047", log.Line(0));
    }

    [Fact]
    public async Task Sending_equipment_to_the_shop_and_closing_the_order()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Shop);
        Assert.Equal("10/12/2026 | Submersible Pump | South | 2 | Impeller worn | $0.00 | Close\n10/12/2026 | Scissor Lift | Main Yard | 1 | Annual inspection | $0.00 | Close",
            (await App.Table(Ui.Shop.List)).Text);
        Assert.Equal("Main Yard", await App.Read(Ui.Shop.Branch));
        await App.Set(Ui.Shop.Equipment, "Generator");
        await App.Set(Ui.Shop.Qty, "2");
        await App.Set(Ui.Shop.Work, "Oil change");
        await App.Press(Ui.Shop.Send);
        Assert.Equal("10 | 7", Db.Stock(12, 1));
        Assert.Equal("12 | 1 | -2 | To shop | null | 2026-10-19", Db.StockLog());
        Assert.Equal("10/19/2026 | Generator | Main Yard | 2 | Oil change | $0.00 | Close", (await App.Table(Ui.Shop.List)).Line(0));
        await App.PressInRow(Ui.Shop.List, 0, "Close");
        Assert.Equal("Generator, Oil change", await App.Read(Ui.Shop.Closing));
        foreach (var bad in new[] { "", "-0.01", "x" })
        {
            await App.Set(Ui.Shop.Cost, bad);
            await App.Press(Ui.Shop.Close);
            Assert.Equal("Enter the cost.", await App.Error());
        }
        await App.Set(Ui.Shop.Cost, "85.50");
        await App.Press(Ui.Shop.Close);
        Assert.Equal("10 | 9", Db.Stock(12, 1));
        Assert.Equal("12 | 1 | 2 | From shop | null | 2026-10-19", Db.StockLog());
        Assert.Equal("C | 2026-10-19 | 85.5000", Db.Text("SELECT TOP 1 StatusCd, CloseDate, Cost FROM MaintenanceOrders ORDER BY MaintID DESC"));
        await App.Press(Ui.Shop.ShowClosed);
        var t = await App.Table(Ui.Shop.List);
        Assert.Equal(["Opened", "Equipment", "Branch", "Qty", "Work", "Cost"], t.Headers);
        Assert.Equal("10/19/2026 | Generator | Main Yard | 2 | Oil change | $85.50", t.Line(0));
    }

    [Theory]
    [InlineData("5", "Fix", null, "7 | 0")]
    [InlineData("6", "Fix", "Not enough on hand at that branch.", "7 | 5")]
    [InlineData("0", "Fix", "Enter a quantity and the work needed.", "7 | 5")]
    [InlineData("1", " ", "Enter a quantity and the work needed.", "7 | 5")]
    public async Task Only_what_is_on_hand_can_go_to_the_shop(string qty, string work, string? error, string after)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Shop);
        await App.Set(Ui.Shop.Equipment, "Scissor Lift");
        await App.Set(Ui.Shop.Qty, qty);
        await App.Set(Ui.Shop.Work, work);
        await App.Press(Ui.Shop.Send);
        Assert.Equal(error ?? "", await App.Error());
        Assert.Equal(after, Db.Stock(1, 1));
    }

    [Fact]
    public async Task An_order_can_only_be_closed_once()
    {
        await App.SignIn("CTR1");
        var other = await Another("CTR2");
        await App.Open(Screen.Shop);
        await other.Open(Screen.Shop);
        await App.PressInRow(Ui.Shop.List, 1, "Close");
        await other.PressInRow(Ui.Shop.List, 1, "Close");
        await App.Set(Ui.Shop.Cost, "10");
        await App.Press(Ui.Shop.Close);
        await other.Set(Ui.Shop.Cost, "20");
        await other.Press(Ui.Shop.Close);
        Assert.Equal("7 | 6", Db.Stock(1, 1));
        Assert.Equal("10.0000", Db.Text("SELECT Cost FROM MaintenanceOrders WHERE MaintID = 3"));
    }
}
