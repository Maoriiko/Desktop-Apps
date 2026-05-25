using Microsoft.Data.Sqlite;

namespace DatabaseSchemaViewer.Services;

public record TableInfo(string Name, int RowCount, List<ColumnInfo> Columns);
public record ColumnInfo(string Name, string Type, bool NotNull, bool IsPrimaryKey);

public class SchemaService
{
    public async Task<List<TableInfo>> LoadSchemaAsync(string connectionString)
    {
        var tables = new List<TableInfo>();
        await using var conn = new SqliteConnection(connectionString);
        await conn.OpenAsync();

        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name";
        var reader = await cmd.ExecuteReaderAsync();
        var tableNames = new List<string>();
        while (await reader.ReadAsync()) tableNames.Add(reader.GetString(0));
        await reader.CloseAsync();

        foreach (var table in tableNames)
        {
            var colCmd = conn.CreateCommand();
            colCmd.CommandText = $"PRAGMA table_info({table})";
            var colReader = await colCmd.ExecuteReaderAsync();
            var cols = new List<ColumnInfo>();
            while (await colReader.ReadAsync())
                cols.Add(new ColumnInfo(colReader.GetString(1), colReader.GetString(2), colReader.GetInt32(3) == 1, colReader.GetInt32(5) > 0));
            await colReader.CloseAsync();

            var countCmd = conn.CreateCommand();
            countCmd.CommandText = $"SELECT COUNT(*) FROM [{table}]";
            var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            tables.Add(new TableInfo(table, count, cols));
        }
        return tables;
    }

    public async Task<(List<string> Columns, List<List<object?>> Rows)> RunQueryAsync(string connectionString, string sql)
    {
        await using var conn = new SqliteConnection(connectionString);
        await conn.OpenAsync();
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var reader = await cmd.ExecuteReaderAsync();
        var cols = Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetName(i)).ToList();
        var rows = new List<List<object?>>();
        while (await reader.ReadAsync())
            rows.Add(Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? null : reader.GetValue(i)).ToList());
        return (cols, rows);
    }
}
