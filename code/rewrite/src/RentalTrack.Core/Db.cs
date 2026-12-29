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
        await using var cn = new SqlConnection(connectionString);
        await using var cmd = Command(cn, proc, CommandType.StoredProcedure, args);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public Task<object?> Scalar(string proc, object? args = null) => Scalar(proc, CommandType.StoredProcedure, args);

    public Task<object?> ScalarSql(string sql, object? args = null) => Scalar(sql, CommandType.Text, args);

    private async Task<object?> Scalar(string text, CommandType type, object? args)
    {
        await using var cn = new SqlConnection(connectionString);
        await using var cmd = Command(cn, text, type, args);
        await cn.OpenAsync();
        var value = await cmd.ExecuteScalarAsync();
        return value is DBNull ? null : value;
    }

    private async Task<(List<T> First, object? Second)> Run<T>(string text, CommandType type, object? args, Func<Row, T> map, Func<SqlDataReader, object>? second)
    {
        await using var cn = new SqlConnection(connectionString);
        await using var cmd = Command(cn, text, type, args);
        await cn.OpenAsync();
        await using var rd = await cmd.ExecuteReaderAsync();
        var list = new List<T>();
        var row = new Row(rd);
        while (await rd.ReadAsync()) list.Add(map(row));
        object? extra = null;
        if (second != null && await rd.NextResultAsync() && await rd.ReadAsync()) extra = second(rd);
        // An error raised after the rows only shows up once the rest has been read
        while (await rd.NextResultAsync()) { }
        return (list, extra);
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
