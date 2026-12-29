using Microsoft.Data.SqlClient;

namespace RentalTrack.Core;

public sealed record Setting(string Key, string Value);
public sealed record Branch(int Id, string Name);
public sealed record Employee(int Id, string Code, string First, string Last, int BranchId, string BranchName, string Role, bool Active)
{
    public string RoleName => Role switch { "A" => "Admin", "M" => "Manager", _ => "Counter" };
}

/// <summary>The business date, the settings page, branches and employees.</summary>
public sealed class SettingsService(Db db)
{
    /// <summary>"Today" everywhere in the app. It's a setting, not the clock.</summary>
    public async Task<DateTime> Today() => (DateTime)(await db.ScalarSql("SELECT dbo.fnBizDate()"))!;

    public async Task<string> Get(string key) =>
        (await db.ScalarSql("SELECT SettingValue FROM AppSettings WHERE SettingKey = @key", new { key }))?.ToString() ?? "";

    /// <summary>The longest rental counter staff can write or extend to.</summary>
    public async Task<int> MaxRentalDays() => (int)(Typed.Number(await Get("MaxRentalDays")) is { } n
        ? Math.Round(n) : throw new RuleException("The MaxRentalDays setting isn't a number."));

    public Task<List<Setting>> List() => db.Query("usp_Settings_List", null, r => new Setting(r.Str("SettingKey"), r.Str("SettingValue")));

    public async Task Save(CurrentUser user, string key, string value)
    {
        user.MustBeAdmin();
        value = value.Trim();
        if (key == "BusinessDate")
            value = Fmt.DateBox(Typed.Date(value) ?? throw new RuleException("Not a valid date."));
        else if (key != "CompanyName")
        {
            // The rest are numbers of days (question 19)
            if (Typed.Number(value) == null) throw new RuleException("Must be a number.");
            if (Typed.Whole(value) is not >= 0) throw new RuleException("Must be a whole number, zero or more.");
        }
        await db.Exec("usp_Setting_Save", new { SettingKey = key, SettingValue = value });
    }

    public Task<List<Branch>> Branches() => db.Query("usp_Branch_List", null, r => new Branch(r.Int("BranchID"), r.Str("BranchName")));
}

public sealed class StaffService(Db db)
{
    /// <summary>Signs in with an employee code. Unknown and inactive codes get the same message.</summary>
    public async Task<CurrentUser> SignIn(string? code) =>
        await db.One("usp_Employee_Login", new { EmpCode = (code ?? "").Trim() }, r => new CurrentUser(
            r.Int("EmpID"), r.Str("EmpCode"), r.Str("FirstName") + " " + r.Str("LastName"), r.Str("RoleCd"),
            r.Int("BranchID"), r.Str("BranchName"), Guid.NewGuid().ToString("N")))
        ?? throw new RuleException("Employee code not found.");

    public Task<List<Employee>> List() => db.Query("usp_Employee_List", null, r => new Employee(
        r.Int("EmpID"), r.Str("EmpCode"), r.Str("FirstName"), r.Str("LastName"), r.Int("BranchID"), r.Str("BranchName"), r.Str("RoleCd"), r.Bool("Active")));

    /// <summary>Adds the employee if the id is 0.</summary>
    public async Task Save(CurrentUser user, int id, string code, string first, string last, int branchId, string role, bool active)
    {
        user.MustBeAdmin();
        (code, first, last) = (code.Trim(), first.Trim(), last.Trim());
        if (code == "" || first == "" || last == "") throw new RuleException("Code and name are required.");
        try
        {
            await db.Exec("usp_Employee_Save", new
            {
                EmpID = id, EmpCode = code.ToUpperInvariant(), FirstName = first, LastName = last, BranchID = branchId, RoleCd = role, Active = active
            });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new RuleException("That code is already used.");
        }
    }
}
