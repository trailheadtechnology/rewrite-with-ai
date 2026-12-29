using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Charging a customer for damage: 15% on top of the repair cost, up to what the item costs to replace.</summary>
public class DamageCharges(AppFixture fx) : Scenario(fx)
{
    private string Saved(int rental) => Db.Text($"""
        SELECT i.EquipmentID, t.DamageDesc, d.RepairCost, d.ChargeAmt, d.Notes, d.EmpID, d.EnteredDate
        FROM DamageCharges d JOIN DamageTypes t ON t.DamageTypeID = d.DamageTypeID JOIN RentalItems i ON i.RentalItemID = d.RentalItemID
        WHERE d.RentalID = {rental} ORDER BY d.DamageID
        """);

    private string Total(int rental) => Db.Text($"SELECT StatusCd, DamageTotal FROM Rentals WHERE RentalID = {rental}");

    [Fact]
    public async Task Damage_can_be_added_to_an_open_rental()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1048);
        Assert.Equal("R-2048", await App.Read(Ui.Damage.Number));
        Assert.Equal(["Concrete Mixer", "Concrete Saw"], await App.Options(Ui.Damage.Item));
        Assert.Equal("Bent frame, Broken control panel, Cracked housing, Flat or cut tire, Hydraulic leak, Lost key, Total loss",
            string.Join(", ", await App.Options(Ui.Damage.Type)));
        Assert.Equal("450.00", await App.Read(Ui.Damage.Cost));
        await App.Choose(Ui.Damage.Type, "Lost key");
        Assert.Equal("25.00", await App.Read(Ui.Damage.Cost));
        await App.Set(Ui.Damage.Item, "Concrete Saw");
        await App.Set(Ui.Damage.Notes, "Key left on site");
        await App.Press(Ui.Damage.Calculate);
        Assert.Equal("Customer charge $28.75", await App.Read(Ui.Damage.Charge));
        await App.Press(Ui.Damage.Add);

        var t = await App.Table(Ui.Damage.List);
        Assert.Equal(["Equipment", "Type", "Repair Cost", "Charge", "Notes", ""], t.Headers);
        Assert.Equal("Concrete Saw | Lost key | $25.00 | $28.75 | Key left on site | Delete", t.Text);
        Assert.Equal("", await App.Read(Ui.Damage.Notes));
        Assert.Equal("", await App.Read(Ui.Damage.Charge));
        Assert.Equal("18 | Lost key | 25.0000 | 28.7500 | Key left on site | 4 | 2026-10-19", Saved(1048));
        Assert.Equal("O | 28.7500", Total(1048));
    }

    [Theory]
    [InlineData("0.01", "$0.01", "0.0100")]     // 0.0115
    [InlineData("0.10", "$0.12", "0.1200")]     // 0.115
    [InlineData("0.30", "$0.35", "0.3500")]     // 0.345
    [InlineData("33.33", "$38.33", "38.3300")]  // 38.3295
    [InlineData("1,000", "$1,150.00", "1150.0000")]
    [InlineData("$50", "$57.50", "57.5000")]
    public async Task Charge_is_the_repair_cost_plus_15_percent_with_half_cents_up(string cost, string shown, string saved)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1041);
        await App.Set(Ui.Damage.Cost, cost);
        await App.Press(Ui.Damage.Calculate);
        Assert.Equal("Customer charge " + shown, await App.Read(Ui.Damage.Charge));
        await App.Press(Ui.Damage.Add);

        Assert.Equal($"O | {saved}", Total(1041));
    }

    // The Compactor on R-2043 costs $2,400.00 to replace, and 2086.96 x 1.15 is 2400.004
    [Theory]
    [InlineData("2086.95", "$2,399.99", "2399.9900")]
    [InlineData("2086.96", "$2,400.00", "2400.0000")]
    [InlineData("2086.97", "$2,400.02", "2400.0000")]
    [InlineData("5000", "$5,750.00", "2400.0000")]
    public async Task Charge_stops_at_the_replacement_value_but_the_calculated_amount_does_not_show_that(string cost, string calculated, string saved)
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1043);
        await App.Set(Ui.Damage.Cost, cost);
        await App.Press(Ui.Damage.Calculate);
        Assert.Equal("Customer charge " + calculated, await App.Read(Ui.Damage.Charge));
        await App.Press(Ui.Damage.Add);

        Assert.Equal($"O | {saved}", Total(1043));
    }

    [Fact]
    public async Task The_replacement_value_limit_is_for_each_charge_not_for_the_rental()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1043);
        for (var i = 0; i < 2; i++)
        {
            await App.Set(Ui.Damage.Cost, "3000");
            await App.Press(Ui.Damage.Add);
        }
        Assert.Equal("O | 4800.0000", Total(1043));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("")]
    [InlineData("abc")]
    public async Task Repair_cost_has_to_be_more_than_zero(string cost)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Damage, 1041);
        await App.Set(Ui.Damage.Cost, cost);
        await App.Press(Ui.Damage.Add);

        Assert.Equal("Enter the repair cost.", await App.Error());
        Assert.Equal("O | 0.0000", Total(1041));
    }

    [Fact]
    public async Task Total_loss_starts_at_zero_so_a_cost_has_to_be_typed()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1041);
        await App.Choose(Ui.Damage.Type, "Total loss");
        Assert.Equal("0.00", await App.Read(Ui.Damage.Cost));
        await App.Press(Ui.Damage.Add);
        Assert.Equal("Enter the repair cost.", await App.Error());
    }

    [Fact]
    public async Task Damage_can_be_added_to_and_deleted_from_a_returned_rental()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1040);
        Assert.Equal("Trencher | Cracked housing | $120.00 | $138.00 | - | Delete", (await App.Table(Ui.Damage.List)).Text);
        await App.Choose(Ui.Damage.Type, "Flat or cut tire");
        await App.Press(Ui.Damage.Add);
        Assert.Equal("R | 247.2500", Total(1040));
        await App.PressInRow(Ui.Damage.List, 0, "Delete");
        Assert.Equal("Trencher | Flat or cut tire | $95.00 | $109.25 | - | Delete", (await App.Table(Ui.Damage.List)).Text);
        Assert.Equal("R | 109.2500", Total(1040));
        await App.PressInRow(Ui.Damage.List, 0, "Delete");
        Assert.Equal("None.", (await App.Table(Ui.Damage.List)).Note);
        Assert.Equal("R | 0.0000", Total(1040));
    }

    [Theory]
    [InlineData(1035)] // invoiced
    [InlineData(970)]  // cancelled
    public async Task Invoiced_and_cancelled_rentals_cannot_have_damage_added(int id)
    {
        await App.SignIn("MGR1");
        await App.Open(Screen.Damage, id);
        Assert.Equal(Screen.Rental, App.Where);
    }

    [Fact]
    public async Task Cancelling_a_rental_keeps_its_damage_charge()
    {
        await App.SignIn("CTR1");
        await App.Open(Screen.Damage, 1041);
        await App.Set(Ui.Damage.Cost, "100");
        await App.Press(Ui.Damage.Add);
        await App.Follow("Back to rental");
        Assert.Equal("$115.00", await App.Read(Ui.Rental.Damage));
        Assert.Equal("Scissor Lift | Bent frame | $115.00 | -", (await App.Table(Ui.Rental.DamageList)).Text);
        await App.Press(Ui.Rental.CancelButton);
        Assert.Equal("C | 115.0000", Total(1041));
    }
}
