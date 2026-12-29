using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

public class NightlyJob(AppFixture fx) : Scenario(fx)
{
    private string Log() => Db.Text("SELECT JobName, RunDate, Msg FROM JobLog ORDER BY JobLogID");
    private string Held() => Db.Text("SELECT CustomerID FROM Customers WHERE StatusCd = 'H' ORDER BY CustomerID");

    [Fact]
    public void Moves_the_date_holds_late_payers_and_logs_it()
    {
        Assert.Equal(0, App.RunNightlyJob());

        Assert.Equal("2026-10-20", Db.Text("SELECT SettingValue FROM AppSettings WHERE SettingKey = 'BusinessDate'"));
        Assert.Equal("18", Held()); // Copper Ridge Builders, INV-5843
        Assert.Equal("RollBusinessDate | 2026-10-20 | Business date is now 2026-10-20\nHoldPastDue | 2026-10-20 | 1 customers put on hold\nPurgeLogs | 2026-10-20 | Purged entries before 2024-10-20", Log());
    }

    // INV-5865, Larkspur Builders (58), was due 7/27/2026. The job moves the date first.
    [Theory]
    [InlineData("2026-10-24", "18")]     // 90 days past due after the move
    [InlineData("2026-10-25", "18\n58")] // 91
    public void Hold_starts_after_90_days(string today, string held)
    {
        Db.SetBusinessDate(today);
        Assert.Equal(0, App.RunNightlyJob());
        Assert.Equal(held, Held());
    }

    [Theory]
    [InlineData("2026-10-31", "2026-11-01")]
    [InlineData("2026-12-31", "2027-01-01")]
    [InlineData("2028-02-28", "2028-02-29")]
    public void Date_moves_over_month_ends(string today, string next)
    {
        Db.SetBusinessDate(today);
        Assert.Equal(0, App.RunNightlyJob());
        Assert.Equal(next, Db.Text("SELECT SettingValue FROM AppSettings WHERE SettingKey = 'BusinessDate'"));
    }

    [Fact]
    public void Stock_that_does_not_add_up_is_logged()
    {
        Db.Exec("UPDATE InventoryStock SET QtyOnHand = 4 WHERE EquipmentID = 1 AND BranchID = 1");
        Assert.Equal(0, App.RunNightlyJob());
        Assert.StartsWith("StockCheck | 2026-10-19 | AL-100 at branch 1 shows 4, expected 5\n", Log());
        Assert.Equal("7 | 4", Db.Stock(1, 1)); // it only reports
    }

    [Fact]
    public void Log_entries_over_two_years_old_are_deleted()
    {
        Db.Exec("""
            DELETE FROM InventoryLog;
            INSERT INTO InventoryLog (EquipmentID, BranchID, QtyChange, Reason, LogDate) VALUES (1, 1, 1, 'old', '2024-10-19'), (1, 1, 1, 'kept', '2024-10-20');
            INSERT INTO JobLog (JobName, RunDate, Msg) VALUES ('Old', '2024-10-19', 'x'), ('Kept', '2024-10-20', 'x');
            """);
        Assert.Equal(0, App.RunNightlyJob());
        Assert.Equal("kept", Db.Text("SELECT Reason FROM InventoryLog"));
        Assert.StartsWith("Kept | 2024-10-20 | x\n", Log());
    }

    [Fact]
    public void Stops_at_the_first_step_that_fails()
    {
        Db.Exec("UPDATE AppSettings SET SettingValue = 'abc' WHERE SettingKey = 'HoldAfterDays'");
        Assert.NotEqual(0, App.RunNightlyJob());
        Assert.Equal("RollBusinessDate | 2026-10-20 | Business date is now 2026-10-20", Log()); // no purge
    }
}
