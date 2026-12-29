using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Taking equipment back, late fees and what they do to stock. Today is 10/19/2026 in the sample data.</summary>
public class Returns(AppFixture fx) : Scenario(fx)
{
    // R-2041: Hill Roofing, 1 Scissor Lift at $145, 5% late fee, out 10/7, due 10/14
    private const int ScissorLift = 1041;
    // R-2042: Lake Builders, 1 Excavator at $310, 10%, due 10/15
    private const int Excavator = 1042;
    // R-2043: Ada Paving, 1 Compactor at $66.70, 5%, due 10/15
    private const int Compactor = 1043;
    // R-2047: Quarry Hill Excavating, 2 Light Towers at $100, 5%, due 10/21
    private const int TwoLightTowers = 1047;
    // R-2048: Ironwood Masonry, a Concrete Mixer at $75 and a Concrete Saw at $85, 5%, due 10/21
    private const int MixerAndSaw = 1048;

    private string RentalRow(int id) =>
        Db.Text($"SELECT StatusCd, ReturnDate, RentalAmt, LateFee, DamageTotal FROM Rentals WHERE RentalID = {id}");

    private string ItemRows(int id) =>
        Db.Text($"SELECT Qty, ReturnedQty, LineAmt, LateFee FROM RentalItems WHERE RentalID = {id} ORDER BY RentalItemID");

    [Fact]
    public async Task Return_page_shows_what_is_out_and_the_late_fee_as_of_today()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, ScissorLift);

        Assert.Equal("R-2041", await App.Read(Ui.Return.Number));
        Assert.Equal("Hill Roofing, due 10/14/2026", await App.Read(Ui.Return.Info));
        Assert.Equal("2026-10-19", await App.Read(Ui.Return.Date));
        var t = await App.Table(Ui.Return.Items);
        Assert.Equal(["Back", "Equipment", "Out", "Returning", "Late Fee"], t.Headers);
        Assert.Equal("[x] | Scissor Lift | 1 | [1] | $29.00\n- | - | - | - | $29.00", t.Text);
    }

    [Fact]
    public async Task Returning_everything_closes_the_rental_and_puts_stock_back()
    {
        await App.SignIn("CTR1");
        var before = Db.Stock(1, 1);
        await App.Open(Screen.RentalReturn, ScissorLift);
        await App.Press(Ui.Return.Complete);

        Assert.Equal("All equipment is back.", await App.Read(Ui.Return.Done));
        Assert.Equal("Scissor Lift | 1 | $29.00", (await App.Table(Ui.Return.Fees)).Text);
        Assert.False(await App.Shows(Ui.Return.Complete));
        Assert.Equal("R | 2026-10-19 | 580.0000 | 29.0000 | 0.0000", RentalRow(ScissorLift));
        Assert.Equal("1 | 1 | 580.0000 | 29.0000", ItemRows(ScissorLift));
        Assert.Equal("7 | 5", before);
        Assert.Equal("7 | 6", Db.Stock(1, 1));
        Assert.Equal("1 | 1 | 1 | Rental return | 1041 | 2026-10-19", Db.StockLog());
    }

    // Due 10/14. One day is free, then $145 x 5% = $7.25 a day.
    [Theory]
    [InlineData("2026-10-07", "$0.00", "0.0000")] // the start date is the earliest allowed
    [InlineData("2026-10-13", "$0.00", "0.0000")]
    [InlineData("2026-10-14", "$0.00", "0.0000")]
    [InlineData("2026-10-15", "$0.00", "0.0000")]
    [InlineData("2026-10-16", "$7.25", "7.2500")]
    [InlineData("2026-10-17", "$14.50", "14.5000")]
    [InlineData("2026-10-19", "$29.00", "29.0000")]
    public async Task Late_fee_starts_on_the_second_day_late(string returned, string shown, string saved)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, ScissorLift);
        await App.Set(Ui.Return.Date, returned);
        await App.Press(Ui.Return.Recalculate);
        Assert.Equal(shown, (await App.Table(Ui.Return.Items)).Cell(0, "Late Fee"));
        await App.Press(Ui.Return.Complete);

        Assert.Equal($"R | {returned} | 580.0000 | {saved} | 0.0000", RentalRow(ScissorLift));
    }

    // $66.70 x 5% = $3.335 a day, so the half cent shows which way it rounds.
    [Theory]
    [InlineData("2026-10-17", "$3.34", "3.3400")]
    [InlineData("2026-10-18", "$6.67", "6.6700")]
    [InlineData("2026-10-19", "$10.00", "10.0000", "$10.01", "10.0100")] // 10.005. Question 5: half cents go up
    public async Task Late_fee_with_a_half_cent_goes_to_the_even_cent(string returned, string shown, string saved, string? newShown = null, string? newSaved = null)
    {
        (shown, saved) = Decided("Question 5: half cents go up, like everywhere else", (shown, saved), (newShown ?? shown, newSaved ?? saved));
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, Compactor);
        await App.Set(Ui.Return.Date, returned);
        await App.Press(Ui.Return.Recalculate);
        Assert.Equal(shown, (await App.Table(Ui.Return.Items)).Cell(0, "Late Fee"));
        await App.Press(Ui.Return.Complete);

        Assert.Equal(shown, (await App.Table(Ui.Return.Fees)).Cell(0, "Late Fee"));
        Assert.Equal($"1 | 1 | 200.1000 | {saved}", ItemRows(Compactor));
    }

    [Fact]
    public async Task Late_fee_uses_the_categorys_percent()
    {
        await App.SignIn("CTR3");
        await App.Open(Screen.RentalReturn, Excavator);
        await App.Press(Ui.Return.Complete);

        // 3 days x $310 x 10%
        Assert.Equal("R | 2026-10-19 | 1240.0000 | 93.0000 | 0.0000", RentalRow(Excavator));
    }

    [Fact]
    public async Task Late_fee_uses_the_categorys_percent_today_and_the_rentals_own_daily_rate()
    {
        Db.Exec("UPDATE EquipmentCategories SET LateFeePct = 0.0750 WHERE CategoryID = 1; UPDATE Equipment SET DailyRate = 500 WHERE EquipmentID = 1");
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, ScissorLift);
        await App.Press(Ui.Return.Complete);

        // 4 days x $145 x 7.5%
        Assert.Equal("R | 2026-10-19 | 580.0000 | 43.5000 | 0.0000", RentalRow(ScissorLift));
    }

    [Fact]
    public async Task Part_of_a_line_can_come_back_and_late_fees_add_up()
    {
        Db.SetBusinessDate("2026-10-25");
        await App.SignIn("CTR3");
        await App.Open(Screen.RentalReturn, TwoLightTowers);
        Assert.Equal("$30.00", (await App.Table(Ui.Return.Items)).Cell(0, "Late Fee")); // 3 days x $5 x 2
        await App.SetInRow(Ui.Return.Items, 0, "Returning", "1");
        await App.Press(Ui.Return.Recalculate);
        var t = await App.Table(Ui.Return.Items);
        Assert.Equal("[x] | Light Tower | 2 | [1] | $15.00\n- | - | - | - | $15.00", t.Text);
        await App.Press(Ui.Return.Complete);

        Assert.Equal("Return saved. Some equipment is still out.", await App.Read(Ui.Return.Done));
        Assert.False(await App.Shows(Ui.Return.InvoiceNow));
        Assert.Equal("O | null | 1000.0000 | 15.0000 | 0.0000", RentalRow(TwoLightTowers));
        Assert.Equal("2 | 1 | 1000.0000 | 15.0000", ItemRows(TwoLightTowers));

        Db.SetBusinessDate("2026-10-26");
        await App.Open(Screen.RentalReturn, TwoLightTowers);
        Assert.Equal("[x] | Light Tower | 1 | [1] | $20.00\n- | - | - | - | $20.00", (await App.Table(Ui.Return.Items)).Text);
        await App.Press(Ui.Return.Complete);

        Assert.Equal("All equipment is back.", await App.Read(Ui.Return.Done));
        Assert.Equal("Light Tower | 2 | $35.00", (await App.Table(Ui.Return.Fees)).Text);
        Assert.Equal("R | 2026-10-26 | 1000.0000 | 35.0000 | 0.0000", RentalRow(TwoLightTowers));
        Assert.Equal("23 | 2 | 1 | Rental return | 1047 | 2026-10-25\n23 | 2 | 1 | Rental return | 1047 | 2026-10-26", Db.StockLog(2));
    }

    [Fact]
    public async Task An_unchecked_line_stays_out_and_has_no_fee()
    {
        Db.SetBusinessDate("2026-10-25");
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, MixerAndSaw);
        Assert.Equal("[x] | Concrete Mixer | 1 | [1] | $11.25\n[x] | Concrete Saw | 1 | [1] | $12.75\n- | - | - | - | $24.00",
            (await App.Table(Ui.Return.Items)).Text);
        await App.SetInRow(Ui.Return.Items, 1, "Back", "off");
        await App.Press(Ui.Return.Recalculate);
        Assert.Equal("[x] | Concrete Mixer | 1 | [1] | $11.25\n[ ] | Concrete Saw | 1 | [1] | $0.00\n- | - | - | - | $11.25",
            (await App.Table(Ui.Return.Items)).Text);
        await App.Press(Ui.Return.Complete);

        Assert.Equal("Return saved. Some equipment is still out.", await App.Read(Ui.Return.Done));
        Assert.Equal("1 | 1 | 300.0000 | 11.2500\n1 | 0 | 340.0000 | 0.0000", ItemRows(MixerAndSaw));

        await App.Open(Screen.RentalReturn, MixerAndSaw);
        Assert.Equal("[x] | Concrete Saw | 1 | [1] | $12.75\n- | - | - | - | $12.75", (await App.Table(Ui.Return.Items)).Text);
    }

    [Fact]
    public async Task Returning_on_time_has_no_late_fees()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, MixerAndSaw);
        await App.Press(Ui.Return.Complete);

        Assert.Equal("All equipment is back.", await App.Read(Ui.Return.Done));
        Assert.Equal("No late fees.", (await App.Table(Ui.Return.Fees)).Note);
        // Early, and the rental amount stays the same
        Assert.Equal("R | 2026-10-19 | 640.0000 | 0.0000 | 0.0000", RentalRow(MixerAndSaw));
    }

    [Theory]
    [InlineData("2026-10-06", "Return date must be between the start date and today.")]
    [InlineData("2026-10-20", "Return date must be between the start date and today.")]
    [InlineData("", "Enter a valid return date.")]
    public async Task Return_date_has_to_be_from_the_start_date_to_today(string date, string error)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.RentalReturn, ScissorLift);
        await App.Set(Ui.Return.Date, date);
        await App.Press(Ui.Return.Recalculate);
        Assert.Equal(error, await App.Error());
        await App.Press(Ui.Return.Complete);

        Assert.Equal(error, await App.Error());
        Assert.Equal("O | null | 580.0000 | 0.0000 | 0.0000", RentalRow(ScissorLift));
        Assert.Equal("7 | 5", Db.Stock(1, 1));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("3")]
    [InlineData("1.5")]
    [InlineData("two")]
    [InlineData("")]
    public async Task Quantity_has_to_be_from_one_to_what_is_out(string qty)
    {
        await App.SignIn("CTR3");
        await App.Open(Screen.RentalReturn, TwoLightTowers);
        await App.SetInRow(Ui.Return.Items, 0, "Returning", qty);
        await App.Press(Ui.Return.Recalculate);
        Assert.Equal("Check the quantity on line 1.", await App.Error());
        await App.Press(Ui.Return.Complete);

        Assert.Equal("Check the quantity on line 1.", await App.Error());
        Assert.Equal("2 | 0 | 1000.0000 | 0.0000", ItemRows(TwoLightTowers));
    }

    [Fact]
    public async Task One_bad_line_stops_the_whole_return()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, MixerAndSaw);
        await App.SetInRow(Ui.Return.Items, 1, "Returning", "2");
        await App.Press(Ui.Return.Complete);

        Assert.Equal("Check the quantity on line 2.", await App.Error());
        Assert.Equal("1 | 0 | 300.0000 | 0.0000\n1 | 0 | 340.0000 | 0.0000", ItemRows(MixerAndSaw));
    }

    [Fact]
    public async Task A_bad_quantity_on_an_unchecked_line_does_not_matter()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, MixerAndSaw);
        await App.SetInRow(Ui.Return.Items, 1, "Returning", "9");
        await App.SetInRow(Ui.Return.Items, 1, "Back", "off");
        await App.Press(Ui.Return.Complete);

        Assert.Equal("Return saved. Some equipment is still out.", await App.Read(Ui.Return.Done));
    }

    [Fact]
    public async Task At_least_one_line_has_to_be_checked()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, ScissorLift);
        await App.SetInRow(Ui.Return.Items, 0, "Back", "off");
        await App.Press(Ui.Return.Complete);

        Assert.Equal("Nothing checked.", await App.Error());
        Assert.Equal("O | null | 580.0000 | 0.0000 | 0.0000", RentalRow(ScissorLift));
    }

    [Fact]
    public async Task Enter_works_out_the_late_fees_without_saving()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, 1041);
        await App.Set(Ui.Return.Date, "2026-10-17");
        await App.PressEnter(Ui.Return.Date);
        Assert.Equal("$14.50", (await App.Table(Ui.Return.Items)).Rows.Last().Cells[4]);
        Assert.Equal("O", Db.Text("SELECT StatusCd FROM Rentals WHERE RentalID = 1041"));
    }

    [Fact]
    public async Task A_rental_that_is_not_open_goes_to_the_rental_page_instead()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, 1037);

        Assert.Equal(Screen.Rental, App.Where);
        Assert.Equal("R-2037", await App.Read(Ui.Rental.Number));
    }

    [Fact]
    public async Task Two_people_returning_the_same_rental_at_once_both_count()
    {
        await App.SignIn("CTR1");
        var other = await Another("CTR2");
        await App.Open(Screen.RentalReturn, ScissorLift);
        await other.Open(Screen.RentalReturn, ScissorLift);
        await App.Press(Ui.Return.Complete);
        await other.Press(Ui.Return.Complete);

        const string decision = "Question 9: check again when saving and refuse the second return";
        Assert.Equal(Decided(decision, "All equipment is back.", ""), await other.Read(Ui.Return.Done));
        Assert.Equal(Decided(decision, "", "Someone else already returned this rental."), await other.Error());
        Assert.Equal(Decided(decision, "1 | 2 | 580.0000 | 58.0000", "1 | 1 | 580.0000 | 29.0000"), ItemRows(ScissorLift));
        Assert.Equal(Decided(decision, "7 | 7", "7 | 6"), Db.Stock(1, 1)); // one of the 7 is in the shop, so 6 is right
    }

    [Fact]
    public async Task Two_people_returning_part_of_the_same_line_at_once()
    {
        await App.SignIn("CTR3");
        var other = await Another("CTR1");
        await App.Open(Screen.RentalReturn, TwoLightTowers);
        await other.Open(Screen.RentalReturn, TwoLightTowers);
        await App.SetInRow(Ui.Return.Items, 0, "Returning", "1");
        await App.Press(Ui.Return.Complete);
        await other.SetInRow(Ui.Return.Items, 0, "Returning", "1");
        await other.Press(Ui.Return.Complete);

        const string decision = "Question 9: check again when saving and refuse the second return";
        Assert.Equal(Decided(decision, "", "Someone else changed this rental. Check what's still out and try again."), await other.Error());
        Assert.Equal(Decided(decision, "2 | 2 | 1000.0000 | 0.0000", "2 | 1 | 1000.0000 | 0.0000"), ItemRows(TwoLightTowers));
        if (!IsNew) return;
        // The page now shows what's really still out, and that can be returned
        Assert.Equal("[x] | Light Tower | 1 | [1] | $0.00\n- | - | - | - | $0.00", (await other.Table(Ui.Return.Items)).Text);
        await other.Press(Ui.Return.Complete);
        Assert.Equal("2 | 2 | 1000.0000 | 0.0000", ItemRows(TwoLightTowers));
    }

    [Fact]
    public async Task Links_after_a_return_go_to_damage_the_rental_and_the_invoice()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.RentalReturn, ScissorLift);
        await App.Press(Ui.Return.Complete);
        await App.Follow("Invoice now");
        Assert.Equal(Screen.Invoicing, App.Where);
        Assert.Equal("R-2041 - Hill Roofing", await App.Read(Ui.Invoicing.Heading));

        await App.Open(Screen.RentalReturn, Compactor);
        await App.Press(Ui.Return.Complete);
        await App.Follow("Add damage");
        Assert.Equal(Screen.Damage, App.Where);
        Assert.Equal("R-2043", await App.Read(Ui.Damage.Number));
        await App.Follow("Back to rental");
        Assert.Equal("R-2043", await App.Read(Ui.Rental.Number));
        Assert.Equal("Returned", await App.Read(Ui.Rental.Status));
    }
}
