namespace MiniDataProfiler;

using System.Data;
using System.Data.Common;

using Microsoft.Data.Sqlite;

public sealed class ReaderDelegationTests
{
    private const string Sql =
        "CREATE TEMP TABLE t (i INTEGER NOT NULL PRIMARY KEY, r REAL, s TEXT, b BLOB, n TEXT, d TEXT, g TEXT);" +
        "INSERT INTO t VALUES (65, 1.5, 'text', x'010203', NULL, '2026-12-29 01:02:03', '00112233-4455-6677-8899-aabbccddeeff');" +
        "INSERT INTO t VALUES (66, 2.5, 'next', x'04', 'x', '2026-12-30', '00112233-4455-6677-8899-aabbccddeeff');" +
        "SELECT * FROM t ORDER BY i; SELECT 'second' AS other";

    private static object? Call(Func<DbDataReader, object?> func, DbDataReader reader)
    {
        try
        {
            return func(reader);
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidCastException or NotSupportedException or ArgumentException)
        {
            return ex.GetType();
        }
    }

    private static object?[] Fill(Func<object[], int> func)
    {
        var values = new object[7];
        return [func(values), .. values];
    }

    private static byte[] ReadAll(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        stream.Dispose();
        return memory.ToArray();
    }

    private static string ReadAll(TextReader reader)
    {
        using (reader)
        {
            return reader.ReadToEnd();
        }
    }

    private static object ReadBytes(DbDataReader reader)
    {
        var buffer = new byte[4];
        return (reader.GetBytes(3, 1, buffer, 1, 2), Convert.ToHexString(buffer));
    }

    private static object ReadChars(DbDataReader reader)
    {
        var buffer = new char[4];
        return (reader.GetChars(2, 1, buffer, 1, 2), new string(buffer));
    }

    private static string Dump(DataTable? table) =>
        String.Join('\n', table!.Rows.Cast<DataRow>().Select(static x => String.Join(',', x.ItemArray)));

    private static readonly Dictionary<string, Func<DbDataReader, object?>> Members = new()
    {
        [nameof(DbDataReader.Depth)] = static x => x.Depth,
        [nameof(DbDataReader.FieldCount)] = static x => x.FieldCount,
        [nameof(DbDataReader.VisibleFieldCount)] = static x => x.VisibleFieldCount,
        [nameof(DbDataReader.HasRows)] = static x => x.HasRows,
        [nameof(DbDataReader.IsClosed)] = static x => x.IsClosed,
        [nameof(DbDataReader.RecordsAffected)] = static x => x.RecordsAffected,
        ["Item[int]"] = static x => x[2],
        ["Item[string]"] = static x => x["s"],
        [nameof(DbDataReader.GetName)] = static x => x.GetName(1),
        [nameof(DbDataReader.GetOrdinal)] = static x => x.GetOrdinal("s"),
        [nameof(DbDataReader.GetDataTypeName)] = static x => x.GetDataTypeName(1),
        [nameof(DbDataReader.GetFieldType)] = static x => x.GetFieldType(1),
        [nameof(DbDataReader.GetProviderSpecificFieldType)] = static x => x.GetProviderSpecificFieldType(1),
        [nameof(DbDataReader.GetSchemaTable)] = static x => Dump(x.GetSchemaTable()),
        [nameof(DbDataReaderExtensions.GetColumnSchema)] = static x => String.Join(',', x.GetColumnSchema().Select(static c => $"{c.ColumnName}:{c.DataTypeName}:{c.IsKey}")),
        [nameof(DbDataReader.GetBoolean)] = static x => x.GetBoolean(0),
        [nameof(DbDataReader.GetByte)] = static x => x.GetByte(0),
        [nameof(DbDataReader.GetBytes)] = ReadBytes,
        [nameof(DbDataReader.GetChar)] = static x => x.GetChar(0),
        [nameof(DbDataReader.GetChars)] = ReadChars,
        [nameof(DbDataReader.GetDateTime)] = static x => x.GetDateTime(5),
        [nameof(DbDataReader.GetDecimal)] = static x => x.GetDecimal(1),
        [nameof(DbDataReader.GetDouble)] = static x => x.GetDouble(1),
        [nameof(DbDataReader.GetFloat)] = static x => x.GetFloat(1),
        [nameof(DbDataReader.GetGuid)] = static x => x.GetGuid(6),
        [nameof(DbDataReader.GetInt16)] = static x => x.GetInt16(0),
        [nameof(DbDataReader.GetInt32)] = static x => x.GetInt32(0),
        [nameof(DbDataReader.GetInt64)] = static x => x.GetInt64(0),
        [nameof(DbDataReader.GetString)] = static x => x.GetString(2),
        [nameof(DbDataReader.GetValue)] = static x => x.GetValue(3),
        [nameof(DbDataReader.GetValues)] = static x => Fill(x.GetValues),
        [nameof(DbDataReader.GetProviderSpecificValue)] = static x => x.GetProviderSpecificValue(1),
        [nameof(DbDataReader.GetProviderSpecificValues)] = static x => Fill(x.GetProviderSpecificValues),
        [nameof(DbDataReader.GetFieldValue)] = static x => x.GetFieldValue<DateTimeOffset>(5),
        [nameof(DbDataReader.GetStream)] = static x => ReadAll(x.GetStream(3)),
        [nameof(DbDataReader.GetTextReader)] = static x => ReadAll(x.GetTextReader(2)),
        [nameof(DbDataReader.IsDBNull)] = static x => (x.IsDBNull(3), x.IsDBNull(4)),
        [nameof(DbDataReader.GetData)] = static x => x.GetData(0)
    };

    public static TheoryData<string> MemberNames => [.. Members.Keys];

    private static SqliteConnection CreateInnerConnection() => new("Data Source=:memory:");

    private static ProfileDbConnection CreateConnection(IProfileListener listener, SqliteConnection inner)
    {
        var con = new ProfileDbConnection(listener, inner, new ProfilerOption { WrapDataReader = true });
        con.Open();
        return con;
    }

    [Theory]
    [MemberData(nameof(MemberNames))]
    public void MemberReturnsInnerValue(string name)
    {
        // Arrange
        using var inner = CreateInnerConnection();
        using var con = CreateConnection(new RecordingListener(), inner);
        using var cmd = con.CreateCommand();
        cmd.CommandText = Sql;
        using var sqlite = CreateInnerConnection();
        sqlite.Open();
        using var expectedCmd = sqlite.CreateCommand();
        expectedCmd.CommandText = Sql;
        using var reader = cmd.ExecuteReader();
        using var expected = expectedCmd.ExecuteReader();
        Assert.True(reader.Read());
        Assert.True(expected.Read());

        // Act & Assert
        Assert.IsNotType<SqliteDataReader>(reader);
        Assert.Equal(Call(Members[name], expected), Call(Members[name], reader));
    }

    [Fact]
    public void RecordsReadIncludesEveryResultSync()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerConnection();
        using var con = CreateConnection(listener, inner);
        using var cmd = con.CreateCommand();
        cmd.CommandText = Sql;

        // Act
        List<string> values = [];
        using (var reader = cmd.ExecuteReader())
        {
            do
            {
                while (reader.Read())
                {
                    values.Add(reader.GetString(0));
                }
            }
            while (reader.NextResult());

            reader.Close();
            Assert.True(reader.IsClosed);
        }

        // Assert
        Assert.Equal(["65", "66", "second"], values);
        Assert.Equal(3, listener.LastRecordsRead);
    }

    [Fact]
    public async Task RecordsReadIncludesEveryResultAsync()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var listener = new RecordingListener();
        await using var inner = CreateInnerConnection();
        await using var con = CreateConnection(listener, inner);
        await using var cmd = con.CreateCommand();
        cmd.CommandText = Sql;

        // Act
        List<string> values = [];
        var reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(true);
        do
        {
            while (await reader.ReadAsync(token).ConfigureAwait(true))
            {
                Assert.False(await reader.IsDBNullAsync(0, token).ConfigureAwait(true));
                values.Add(await reader.GetFieldValueAsync<string>(0, token).ConfigureAwait(true));
            }
        }
        while (await reader.NextResultAsync(token).ConfigureAwait(true));

        await reader.CloseAsync().ConfigureAwait(true);
        Assert.True(reader.IsClosed);
        await reader.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.Equal(["65", "66", "second"], values);
        Assert.Equal(3, listener.LastRecordsRead);
    }

    [Fact]
    public async Task IsDBNullAsyncReturnsInnerValue()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var inner = CreateInnerConnection();
        await using var con = CreateConnection(new RecordingListener(), inner);
        await using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT NULL";

        // Act
        var reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(true);
        await reader.ReadAsync(token).ConfigureAwait(true);

        // Assert
        Assert.True(await reader.IsDBNullAsync(0, token).ConfigureAwait(true));
        await reader.DisposeAsync().ConfigureAwait(true);
    }

    [Fact]
    public void EnumeratorCountsRecords()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerConnection();
        using var con = CreateConnection(listener, inner);
        using var cmd = con.CreateCommand();
        cmd.CommandText = Sql;

        // Act
        List<object> values;
        using (var reader = cmd.ExecuteReader())
        {
            values = reader.Cast<IDataRecord>().Select(static x => x.GetValue(2)).ToList();
        }

        // Assert
        Assert.Equal(["text", "next"], values);
        Assert.Equal(2, listener.LastRecordsRead);
    }
}
