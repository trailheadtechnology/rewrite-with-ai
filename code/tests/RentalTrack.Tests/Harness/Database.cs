using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace RentalTrack.Tests.Harness;

/// <summary>
/// Direct access to the RentalTrack database, for setting up a case and checking what was saved.
/// rebuild.cmd runs once for each test run. After that, each test gets the same data back from a backup of it.
/// </summary>
public sealed class Database(string server)
{
    private const string BackupName = "RentalTrack_tests.bak";

    private string ConnStr(string db) =>
        $"Data Source={server};Initial Catalog={db};Integrated Security=True;Encrypt=False;Pooling=False";

    public string Server => server;

    /// <param name="applyCmd">Adds the new app's own procedure. Null for the old app, which never sees it.</param>
    public void Rebuild(string rebuildCmd, string? applyCmd)
    {
        foreach (var cmd in new[] { rebuildCmd, applyCmd })
        {
            if (cmd == null) continue;
            var (code, text) = Cmd.Run(cmd, server);
            if (code != 0) throw new InvalidOperationException($"{Path.GetFileName(cmd)} failed: {text}");
        }
        Master($"BACKUP DATABASE RentalTrack TO DISK = '{BackupName}' WITH INIT, FORMAT, COPY_ONLY");
    }

    public void Reset()
    {
        // Taking the database offline took about three seconds while the app kept idle connections. Closing them first avoids that.
        Master($"""
            DECLARE @k nvarchar(max) = N'';
            SELECT @k += N'KILL ' + CONVERT(nvarchar(10), session_id) + N';' FROM sys.dm_exec_sessions
            WHERE database_id = DB_ID('RentalTrack') AND session_id <> @@SPID AND is_user_process = 1;
            EXEC (@k);
            ALTER DATABASE RentalTrack SET OFFLINE WITH ROLLBACK IMMEDIATE;
            RESTORE DATABASE RentalTrack FROM DISK = '{BackupName}' WITH REPLACE;
            """);
    }

    private void Master(string sql)
    {
        using var cn = new SqlConnection(ConnStr("master"));
        cn.Open();
        using var cmd = new SqlCommand(sql, cn) { CommandTimeout = 120 };
        cmd.ExecuteNonQuery();
    }

    public int Exec(string sql)
    {
        using var cn = new SqlConnection(ConnStr("RentalTrack"));
        cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        return cmd.ExecuteNonQuery();
    }

    public List<object?[]> Rows(string sql)
    {
        using var cn = new SqlConnection(ConnStr("RentalTrack"));
        cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        using var rd = cmd.ExecuteReader();
        var list = new List<object?[]>();
        while (rd.Read())
        {
            var row = new object?[rd.FieldCount];
            for (var i = 0; i < row.Length; i++) row[i] = rd.IsDBNull(i) ? null : rd.GetValue(i);
            list.Add(row);
        }
        return list;
    }

    /// <summary>
    /// The result as text, one line for each row with the values separated by " | ".
    /// Money shows its four decimals, dates are yyyy-MM-dd and empty values are "null".
    /// </summary>
    public string Text(string sql) => string.Join("\n", Rows(sql).Select(r => string.Join(" | ", r.Select(Show))));

    private static string Show(object? v) => v switch
    {
        null => "null",
        DateTime d => d.ToString(d.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss"),
        decimal m => m.ToString("0.0000"),
        bool b => b ? "1" : "0",
        _ => v.ToString()!
    };

    // Shorthand the scenarios use a lot.

    public void SetBusinessDate(string date) =>
        Exec($"UPDATE AppSettings SET SettingValue = '{date}' WHERE SettingKey = 'BusinessDate'");

    /// <summary>"owned | on hand"</summary>
    public string Stock(int equipmentId, int branchId) =>
        Text($"SELECT QtyOwned, QtyOnHand FROM InventoryStock WHERE EquipmentID = {equipmentId} AND BranchID = {branchId}");

    /// <summary>The newest stock log lines, oldest first: equipment, branch, change, reason, rental, date.</summary>
    public string StockLog(int count = 1) =>
        Text($"SELECT EquipmentID, BranchID, QtyChange, Reason, RentalID, LogDate FROM (SELECT TOP {count} * FROM InventoryLog ORDER BY LogID DESC) x ORDER BY LogID");
}

internal static class Cmd
{
    public static (int Code, string Text) Run(string file, string args)
    {
        var psi = new ProcessStartInfo("cmd.exe", $"/c \"\"{file}\" {args}\"")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEndAsync();
        var text = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, text + err.Result);
    }
}
