using RentalTrack.Tests.Harness;

namespace RentalTrack.Tests.Scenarios;

/// <summary>Settings and employees.</summary>
public class Administration(AppFixture fx) : Scenario(fx)
{
    private async Task Edit(string key, string value)
    {
        await App.Open(Screen.Settings);
        var row = Array.FindIndex((await App.Table(Ui.Settings.List)).Rows.ToArray(), r => r.Cells[0] == key);
        await App.PressInRow(Ui.Settings.List, row, "Edit");
        await App.SetInRow(Ui.Settings.List, row, "Value", value);
        await App.PressInRow(Ui.Settings.List, row, "Update");
    }

    private string Setting(string key) => Db.Text($"SELECT SettingValue FROM AppSettings WHERE SettingKey = '{key}'");

    private const string WholeDays = "Must be a whole number, zero or more.";

    [Theory]
    [InlineData("BusinessDate", "11/2/2026", "Saved.", "2026-11-02")]
    [InlineData("BusinessDate", "2026-02-30", "Not a valid date.", "2026-10-19")]
    [InlineData("TermsDays", " 45 ", "Saved.", "45")]
    [InlineData("TermsDays", "net 45", "Must be a number.", "30")]
    [InlineData("TermsDays", "", "Must be a number.", "30")]
    [InlineData("HoldAfterDays", "60", "Saved.", "60")]
    // Question 19: refuse negative numbers, and only whole numbers for days
    [InlineData("MaxRentalDays", "-1", "Saved.", "-1", WholeDays, "90")]
    [InlineData("HoldAfterDays", "-1", "Saved.", "-1", WholeDays, "90")]
    [InlineData("TermsDays", "30.5", "Saved.", "30.5", WholeDays, "30")]
    [InlineData("TermsDays", "0", "Saved.", "0")]
    [InlineData("CompanyName", "New Name", "Saved.", "New Name")]
    public async Task Changing_settings(string key, string value, string message, string saved, string? newMessage = null, string? newSaved = null)
    {
        (message, saved) = Decided("Question 19: refuse negative numbers, and only whole numbers for days", (message, saved), (newMessage ?? message, newSaved ?? saved));
        await App.SignIn("ADMIN");
        await Edit(key, value);
        Assert.Equal(message, await App.Ok());
        Assert.Equal(saved, Setting(key));
    }

    [Fact]
    public async Task Cancelling_a_setting_change()
    {
        await App.SignIn("ADMIN");
        await App.Open(Screen.Settings);
        Assert.Equal("BusinessDate | 2026-10-19 | Edit\nCompanyName | RentalTrack Equipment Co. | Edit\nHoldAfterDays | 90 | Edit\nMaxRentalDays | 90 | Edit\nTermsDays | 30 | Edit",
            (await App.Table(Ui.Settings.List)).Text);
        await App.PressInRow(Ui.Settings.List, 4, "Edit");
        await App.SetInRow(Ui.Settings.List, 4, "Value", "99");
        await App.PressInRow(Ui.Settings.List, 4, "Cancel");
        Assert.Equal("TermsDays | 30 | Edit", (await App.Table(Ui.Settings.List)).Line(4));
        Assert.Equal("30", Setting("TermsDays"));
    }

    [Fact]
    public async Task Employees_can_be_added_and_changed()
    {
        await App.SignIn("ADMIN");
        await App.Open(Screen.Employees);
        var t = await App.Table(Ui.Employees.List);
        Assert.Equal(["Code", "Name", "Branch", "Role", "Active"], t.Headers);
        Assert.Equal("""
            MGR2 | Brandt, Helen | East | Manager | [x]
            CTR1 | Ferrante, Luis | Main Yard | Counter | [x]
            CTR4 | Halloran, Mei | South | Counter | [x]
            OLD1 | Kessing, Walt | Main Yard | Counter | [ ]
            CTR2 | Nandakar, Priti | Main Yard | Counter | [x]
            MGR1 | Oyelaran, Marcus | Main Yard | Manager | [x]
            CTR3 | Tasker, Owen | East | Counter | [x]
            ADMIN | Whitlock, Dana | Main Yard | Admin | [x]
            """.ReplaceLineEndings("\n"), t.Text);
        Assert.Equal("Add employee", await App.Read(Ui.Employees.Mode));
        await App.Set(Ui.Employees.Code, "ctr5");
        await App.Press(Ui.Employees.Save);
        Assert.Equal("Code and name are required.", await App.Error());
        await App.Set(Ui.Employees.First, "Ana");
        await App.Set(Ui.Employees.Last, "Abbot");
        await App.Set(Ui.Employees.Branch, "South");
        await App.Set(Ui.Employees.Role, "Manager");
        await App.Press(Ui.Employees.Save);
        Assert.Equal("CTR5 | Ana | Abbot | 3 | M | 1", Db.Text("SELECT EmpCode, FirstName, LastName, BranchID, RoleCd, Active FROM Employees WHERE EmpCode = 'CTR5'"));
        Assert.Equal("", await App.Read(Ui.Employees.Code));

        await App.PressInRow(Ui.Employees.List, 0, "CTR5");
        Assert.Equal("Edit employee", await App.Read(Ui.Employees.Mode));
        Assert.Equal("Ana", await App.Read(Ui.Employees.First));
        await App.Set(Ui.Employees.Role, "Counter");
        await App.Set(Ui.Employees.Active, "off");
        await App.Press(Ui.Employees.Save);
        Assert.Equal("CTR5 | Ana | Abbot | 3 | C | 0", Db.Text("SELECT EmpCode, FirstName, LastName, BranchID, RoleCd, Active FROM Employees WHERE EmpCode = 'CTR5'"));
        Assert.Equal("Add employee", await App.Read(Ui.Employees.Mode));
    }

    [Fact]
    public async Task An_employee_code_can_only_be_used_once()
    {
        await App.SignIn("ADMIN");
        await App.Open(Screen.Employees);
        await App.Set(Ui.Employees.Code, "ctr1");
        await App.Set(Ui.Employees.First, "A");
        await App.Set(Ui.Employees.Last, "B");
        await App.Press(Ui.Employees.Save);
        Assert.Equal("That code is already used.", await App.Error());
        Assert.Equal("8", Db.Text("SELECT COUNT(*) FROM Employees"));
    }
}
