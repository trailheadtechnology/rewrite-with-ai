using System.Data;
using Microsoft.Data.SqlClient;

namespace RentalTrack.Core;

/// <summary>Runs stored procedures and queries. Parameters are the properties of an anonymous object.</summary>
public sealed class Db(string connectionString)
{
    public async Task<List<T>> Query<T>(string proc, object? args, Func<Row, T> map) =>
        (await Run(proc, CommandType.StoredProcedure, args, map, null)).First;

    public async Task<List<T>> QuerySql<T>(string sql, object? args, Func<Row, T> map) =>
        (await Run(sql, CommandType.Text, args, map, null)).First;

    /// <summary>For a procedure that gives back rows, then a single value.</summary>
    public async Task<(List<T> First, object? Second)> QueryWithTotal<T>(string proc, object? args, Func<Row, T> map) =>
        await Run(proc, CommandType.StoredProcedure, args, map, rd => rd.GetValue(0));

    public async Task<T?> One<T>(string proc, object? args, Func<Row, T> map) where T : class =>
        (await Query(proc, args, map)).FirstOrDefault();

    public async Task Exec(string proc, object? args = null)
    {
        await using var s = await Open(proc, CommandType.StoredProcedure, args);
        await s.Command.ExecuteNonQueryAsync();
    }

    public Task<object?> Scalar(string proc, object? args = null) => Scalar(proc, CommandType.StoredProcedure, args);

    public Task<object?> ScalarSql(string sql, object? args = null) => Scalar(sql, CommandType.Text, args);

    private readonly AsyncLocal<SqlTransaction?> _current = new();

    /// <summary>
    /// Runs the work as one step. Everything it does through this class, in any service, is saved together or not at all.
    /// Lock what's being checked first, so nobody can change it in between.
    /// </summary>
    public async Task<T> Together<T>(Func<Task<T>> work)
    {
        if (_current.Value != null) return await work();
        await using var cn = new SqlConnection(connectionString);
        await cn.OpenAsync();
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();
        _current.Value = tx;
        try
        {
            var result = await work();
            await tx.CommitAsync();
            return result;
        }
        finally { _current.Value = null; }
    }

    public Task Together(Func<Task> work) => Together(async () => { await work(); return true; });

    /// <summary>Makes others who lock the same rental wait until this step is done.</summary>
    public Task LockRental(int id) => ScalarSql("SELECT RentalID FROM Rentals WITH (UPDLOCK, HOLDLOCK) WHERE RentalID = @id", new { id });

    private async Task<object?> Scalar(string text, CommandType type, object? args)
    {
        await using var s = await Open(text, type, args);
        var cmd = s.Command;
        var value = await cmd.ExecuteScalarAsync();
        return value is DBNull ? null : value;
    }

    private async Task<(List<T> First, object? Second)> Run<T>(string text, CommandType type, object? args, Func<Row, T> map, Func<SqlDataReader, object>? second)
    {
        await using var s = await Open(text, type, args);
        await using var rd = await s.Command.ExecuteReaderAsync();
        var list = new List<T>();
        var row = new Row(rd);
        while (await rd.ReadAsync()) list.Add(map(row));
        object? extra = null;
        if (second != null && await rd.NextResultAsync() && await rd.ReadAsync()) extra = second(rd);
        // An error raised after the rows only shows up once the rest has been read
        while (await rd.NextResultAsync()) { }
        return (list, extra);
    }

    /// <summary>A command on the current transaction, or on a connection of its own.</summary>
    private async Task<Session> Open(string text, CommandType type, object? args)
    {
        if (_current.Value is { } tx)
        {
            var cmd = Command(tx.Connection!, text, type, args);
            cmd.Transaction = tx;
            return new(cmd, null);
        }
        var cn = new SqlConnection(connectionString);
        try { await cn.OpenAsync(); }
        catch { await cn.DisposeAsync(); throw; }
        return new(Command(cn, text, type, args), cn);
    }

    private sealed record Session(SqlCommand Command, SqlConnection? Own) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Command.DisposeAsync();
            if (Own != null) await Own.DisposeAsync();
        }
    }

    private static SqlCommand Command(SqlConnection cn, string text, CommandType type, object? args)
    {
        var cmd = new SqlCommand(text, cn) { CommandType = type };
        if (args != null)
            foreach (var p in args.GetType().GetProperties())
                cmd.Parameters.AddWithValue("@" + p.Name, p.GetValue(args) ?? DBNull.Value);
        return cmd;
    }
}

/// <summary>The current row of a result, by column name.</summary>
public sealed class Row(SqlDataReader rd)
{
    private object? Get(string col) => rd[col] is var v && v is DBNull ? null : v;

    /// <summary>Text, or empty if there's nothing in it.</summary>
    public string Str(string col) => Get(col)?.ToString() ?? "";
    public int Int(string col) => Convert.ToInt32(Get(col));
    public decimal Dec(string col) => Convert.ToDecimal(Get(col));
    public bool Bool(string col) => Convert.ToBoolean(Get(col));
    public DateTime Date(string col) => (DateTime)Get(col)!;
    public DateTime? DateOrNull(string col) => (DateTime?)Get(col);
}
