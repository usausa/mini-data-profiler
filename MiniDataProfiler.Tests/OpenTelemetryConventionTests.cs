namespace MiniDataProfiler;

using System.Data;
using System.Data.Common;
using System.Diagnostics;

using Microsoft.Data.Sqlite;

using MiniDataProfiler.Listener.OpenTelemetry;

[Collection("OpenTelemetry")]
public sealed class OpenTelemetryConventionTests
{
    private const string SourceName = "MiniDataProfiler.Listener.OpenTelemetry";

    private static KeyValuePair<string, object?> Tag(string key, object? value) => KeyValuePair.Create(key, value);

    private static ProviderDbConnection CreateConnection(string typeName, string database)
    {
        var con = ProviderType.Create<ProviderDbConnection>(typeName);
        con.DatabaseName = database;
        return con;
    }

    private static DbBatch CreateBatch(DbConnection con, params string[] texts)
    {
        var batch = con.CreateBatch();
        foreach (var text in texts)
        {
            batch.BatchCommands.Add(new FakeDbBatchCommand { CommandText = text });
        }

        return batch;
    }

    //--------------------------------------------------------------------------------
    // Name and tags
    //--------------------------------------------------------------------------------

    [Theory]
    [InlineData("Microsoft.Data.Sqlite.Test", "sqlite")]
    [InlineData("System.Data.SQLite.Test", "sqlite")]
    [InlineData("Npgsql.Test", "postgresql")]
    [InlineData("MySqlConnector.Test", "mysql")]
    [InlineData("MySql.Data.MySqlClient.Test", "mysql")]
    [InlineData("Microsoft.Data.SqlClient.Test", "microsoft.sql_server")]
    [InlineData("System.Data.SqlClient.Test", "microsoft.sql_server")]
    [InlineData("Oracle.ManagedDataAccess.Client.Test", "oracle.db")]
    [InlineData("Oracle.DataAccess.Client.Test", "oracle.db")]
    [InlineData("Unknown.Test", "other_sql")]
    public void SystemNameIsResolvedFromInnerConnection(string typeName, string expected)
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var inner = CreateConnection(typeName, string.Empty);
        using var con = new ProfileDbConnection(listener, inner);
        using var cmd = con.CreateCommand();
        using var batch = CreateBatch(con, "SELECT 1");

        // Act
        cmd.ExecuteNonQuery();
        batch.ExecuteNonQuery();

        // Assert
        Assert.Equal([expected, expected], recorder.Activities.Select(static x => x.GetTagItem("db.system.name")));
        Assert.Equal([expected, expected], recorder.Activities.Select(static x => x.DisplayName));
        Assert.All(recorder.Activities, static x => Assert.Null(x.GetTagItem("db.namespace")));
    }

    [Fact]
    public void TextCommandUsesDatabaseName()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner);
        using var cmd = con.CreateCommand();
        cmd.CommandText = "UPDATE t SET a = 1";

        // Act
        cmd.ExecuteNonQuery();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal("sales", activity.DisplayName);
        Assert.Equal(ActivityKind.Client, activity.Kind);
        Assert.Equal(ActivityStatusCode.Unset, activity.Status);
        Assert.Equal(
            [
                Tag("db.system.name", "postgresql"),
                Tag("db.namespace", "sales"),
                Tag("db.client.method", "ExecuteNonQuery"),
                Tag("db.query.text", "UPDATE t SET a = 1"),
                Tag("db.response.affected_rows", 1)
            ],
            activity.TagObjects);
    }

    [Fact]
    public void StoredProcedureUsesProcedureName()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption { UseSqlTag = false, UseResultTag = false });
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner);
        using var cmd = con.CreateCommand();
        cmd.CommandText = "get_user";
        cmd.CommandType = CommandType.StoredProcedure;
        using var batch = CreateBatch(con, "get_user");
        batch.BatchCommands[0].CommandType = CommandType.StoredProcedure;

        // Act
        cmd.ExecuteNonQuery();
        batch.ExecuteNonQuery();

        // Assert
        Assert.Equal(["EXECUTE get_user", "EXECUTE get_user"], recorder.Activities.Select(static x => x.DisplayName));
        Assert.Equal(["ExecuteNonQuery", "BatchExecuteNonQuery"], recorder.Activities.Select(static x => x.GetTagItem("db.client.method")));
        Assert.All(recorder.Activities, static x => Assert.Equal(
            [
                Tag("db.system.name", "postgresql"),
                Tag("db.namespace", "sales"),
                Tag("db.operation.name", "EXECUTE"),
                Tag("db.stored_procedure.name", "get_user")
            ],
            x.TagObjects.Take(4)));
        Assert.All(recorder.Activities, static x => Assert.Equal(5, x.TagObjects.Count()));
    }

    [Theory]
    [InlineData("sales", "BATCH sales", new string[0], "", 0)]
    [InlineData("sales", "sales", new[] { "SELECT 1" }, "SELECT 1", null)]
    [InlineData("sales", "BATCH sales", new[] { "SELECT 1", "SELECT 1" }, "SELECT 1", 2)]
    [InlineData("", "BATCH", new[] { "SELECT 1", "SELECT 1", "SELECT 2" }, "SELECT 1; SELECT 1; SELECT 2", 3)]
    public void BatchNameAndTextFollowCount(string database, string name, string[] texts, string text, int? size)
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var inner = CreateConnection("Npgsql.Test", database);
        using var con = new ProfileDbConnection(listener, inner);
        using var batch = CreateBatch(con, texts);

        // Act
        batch.ExecuteNonQuery();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(name, activity.DisplayName);
        Assert.Equal(text, activity.GetTagItem("db.query.text"));
        Assert.Equal(size, activity.GetTagItem("db.operation.batch.size"));
        Assert.Equal(size is null ? null : "BATCH", activity.GetTagItem("db.operation.name"));
        Assert.Null(activity.GetTagItem("db.stored_procedure.name"));
    }

    [Fact]
    public void BatchOfStoredProceduresIsBatch()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner);
        using var batch = CreateBatch(con, "get_user", "get_user");
        batch.BatchCommands[0].CommandType = CommandType.StoredProcedure;
        batch.BatchCommands[1].CommandType = CommandType.StoredProcedure;

        // Act
        batch.ExecuteNonQuery();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal("BATCH sales", activity.DisplayName);
        Assert.Null(activity.GetTagItem("db.stored_procedure.name"));
    }

    [Fact]
    public void BatchDoesNotEmitParameter()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption { UseParameterTag = true });
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner);
        using var batch = CreateBatch(con, "SELECT @a", "SELECT 1");
        batch.BatchCommands[0].Parameters.Add(new SqliteParameter("@a", 1));

        // Act
        batch.ExecuteNonQuery();

        // Assert
        Assert.DoesNotContain(Assert.Single(recorder.Activities).TagObjects, static x => x.Key.StartsWith("db.query.parameter", StringComparison.Ordinal));
    }

    [Fact]
    public void UnnamedParameterUsesIndex()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption { UseParameterTag = true });
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner);
        using var cmd = con.CreateCommand();
        cmd.Parameters.Add(new SqliteParameter("@a", "x"));
        cmd.Parameters.Add(new SqliteParameter { Value = "y" });

        // Act
        cmd.ExecuteNonQuery();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal("x", activity.GetTagItem("db.query.parameter.@a"));
        Assert.Equal("y", activity.GetTagItem("db.query.parameter.1"));
    }

    //--------------------------------------------------------------------------------
    // Data source
    //--------------------------------------------------------------------------------

    [Fact]
    public void DataSourceCommandUsesInnerCommandType()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var inner = new FailDbDataSource();
        using var ds = new ProfileDbDataSource(listener, inner);
        using var cmd = ds.CreateCommand();
        using var batch = ds.CreateBatch();

        // Act
        Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());

        // Assert
        Assert.Equal(["sqlite", "BATCH"], recorder.Activities.Select(static x => x.DisplayName));
        Assert.Equal(["sqlite", "other_sql"], recorder.Activities.Select(static x => x.GetTagItem("db.system.name")));
        Assert.All(recorder.Activities, static x => Assert.Null(x.GetTagItem("db.namespace")));
    }

    [Fact]
    public void DataSourceBatchUsesInnerBatchType()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var innerBatch = ProviderType.Create<FakeDbBatch>("Npgsql.Test");
        using var inner = new FailDbDataSource(innerBatch);
        using var ds = new ProfileDbDataSource(listener, inner);
        using var batch = ds.CreateBatch();

        // Act
        batch.ExecuteNonQuery();

        // Assert
        Assert.Equal("postgresql", Assert.Single(recorder.Activities).GetTagItem("db.system.name"));
    }

    [Fact]
    public void DataSourceDefaultCommandIsOtherSql()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var inner = new FakeDbDataSource("Data Source=:memory:");
        using var ds = new ProfileDbDataSource(listener, inner);
        using var cmd = ds.CreateCommand("SELECT 1");

        // Act
        var result = cmd.ExecuteScalar();

        // Assert
        Assert.Equal(1L, result);
        Assert.Equal("other_sql", Assert.Single(recorder.Activities).DisplayName);
    }

    //--------------------------------------------------------------------------------
    // Result
    //--------------------------------------------------------------------------------

    [Theory]
    [InlineData(-1, true, null)]
    [InlineData(0, true, 0)]
    [InlineData(2, true, 2)]
    [InlineData(2, false, null)]
    public void AffectedRowsIsOmittedWhenNegativeOrDisabled(int rows, bool useResultTag, int? expected)
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption { UseResultTag = useResultTag });
        using var cmd = new SqliteCommand();
        using var reader = new FakeDbDataReader(rows);

        // Act
        var state = listener.NonQueryExecuting(new ProfilerExecutingContext(EventType.ExecuteNonQuery, cmd));
        listener.NonQueryExecuted(new ProfilerExecutedContext<int>(EventType.ExecuteNonQuery, cmd, rows, TimeSpan.Zero), state);
        listener.CommandFinally(new ProfilerFinallyContext(EventType.ExecuteNonQuery, cmd), state);
        state = listener.ReaderExecuting(new ProfilerExecutingContext(EventType.ExecuteReader, cmd));
        listener.ReaderExecuted(new ProfilerExecutedContext<DbDataReader>(EventType.ExecuteReader, cmd, reader, TimeSpan.Zero), state);
        listener.CommandFinally(new ProfilerFinallyContext(EventType.ExecuteReader, cmd, true), state);
        listener.ReaderFinished(new ProfilerReaderFinishedContext(EventType.ExecuteReader, cmd, 4, TimeSpan.Zero), state);

        // Assert
        Assert.Equal([expected, expected], recorder.Activities.Select(static x => (int?)x.GetTagItem("db.response.affected_rows")));
        Assert.Equal(useResultTag ? 4 : null, recorder.Activities[1].GetTagItem("db.response.returned_rows"));
    }

    //--------------------------------------------------------------------------------
    // Failure
    //--------------------------------------------------------------------------------

    private static void Fail(OpenTelemetryListenerOption option, Exception exception)
    {
        using var listener = new OpenTelemetryListener(option);
        using var cmd = new SqliteCommand();
        using var batch = new FakeDbBatch();

        var state = listener.NonQueryExecuting(new ProfilerExecutingContext(EventType.ExecuteNonQuery, cmd));
        listener.CommandFailed(new ProfilerFailedContext(EventType.ExecuteNonQuery, cmd, exception, TimeSpan.Zero), state);
        listener.CommandFinally(new ProfilerFinallyContext(EventType.ExecuteNonQuery, cmd), state);
        state = listener.BatchNonQueryExecuting(new BatchProfilerExecutingContext(EventType.BatchExecuteNonQuery, batch));
        listener.BatchFailed(new BatchProfilerFailedContext(EventType.BatchExecuteNonQuery, batch, exception, TimeSpan.Zero), state);
        listener.BatchFinally(new BatchProfilerFinallyContext(EventType.BatchExecuteNonQuery, batch), state);
    }

    [Fact]
    public void FailureWithSqlStateEmitsStatusCode()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);

        // Act
        Fail(new OpenTelemetryListenerOption(), new StateDbException("duplicate", "23505"));

        // Assert
        Assert.Equal(2, recorder.Activities.Count);
        Assert.All(recorder.Activities, static x =>
        {
            Assert.Equal(ActivityStatusCode.Error, x.Status);
            Assert.Equal("duplicate", x.StatusDescription);
            Assert.Equal("23505", x.GetTagItem("db.response.status_code"));
            Assert.Equal("23505", x.GetTagItem("error.type"));
            Assert.Null(x.GetTagItem("exception.message"));
        });
    }

    [Fact]
    public void FailureWithoutSqlStateEmitsExceptionType()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);

        // Act
        Fail(new OpenTelemetryListenerOption(), new StateDbException("failed"));
        Fail(new OpenTelemetryListenerOption(), new StateDbException("failed", string.Empty));
        Fail(new OpenTelemetryListenerOption(), new TimeoutException("failed"));

        // Assert
        Assert.Equal(
            ["MiniDataProfiler.Mocks.StateDbException", "MiniDataProfiler.Mocks.StateDbException", "System.TimeoutException"],
            recorder.Activities.Where(static (_, i) => i % 2 == 0).Select(static x => x.GetTagItem("error.type")));
        Assert.All(recorder.Activities, static x => Assert.Null(x.GetTagItem("db.response.status_code")));
    }

    [Fact]
    public void FailureKeepsErrorTypeWhenExceptionTagDisabled()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);

        // Act
        Fail(new OpenTelemetryListenerOption { UseExceptionTag = false }, new TimeoutException("secret"));

        // Assert
        Assert.Equal(2, recorder.Activities.Count);
        Assert.All(recorder.Activities, static x =>
        {
            Assert.Equal(ActivityStatusCode.Error, x.Status);
            Assert.Null(x.StatusDescription);
            Assert.Equal("System.TimeoutException", x.GetTagItem("error.type"));
        });
    }

    //--------------------------------------------------------------------------------
    // Sampling
    //--------------------------------------------------------------------------------

    [Fact]
    public void NotRecordedActivityHasNoTags()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        recorder.SamplingResult = ActivitySamplingResult.PropagationData;
        var parameters = 0;
        var option = new OpenTelemetryListenerOption
        {
            UseParameterTag = true,
            UseScalarValueTag = true,
            ParameterValueSelector = x =>
            {
                parameters++;
                return x.Value;
            }
        };
        using var listener = new OpenTelemetryListener(option);
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner, new ProfilerOption { WrapDataReader = true });
        using var cmd = con.CreateCommand();
        cmd.Parameters.Add(new SqliteParameter("@a", 1));
        using var batch = CreateBatch(con, "SELECT 1", "SELECT 2");

        // Act
        cmd.ExecuteNonQuery();
        cmd.ExecuteScalar();
        cmd.ExecuteReader().Dispose();
        batch.ExecuteNonQuery();
        batch.ExecuteScalar();
        batch.ExecuteReader().Dispose();
        Fail(option, new TimeoutException());

        // Assert
        Assert.Equal(8, recorder.Activities.Count);
        Assert.All(recorder.Activities, static x => Assert.Empty(x.TagObjects));
        Assert.Equal(0, parameters);
    }

    [Fact]
    public void NoListenerDoesNotAllocate()
    {
        // Arrange
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption { UseParameterTag = true });
        using var inner = CreateConnection("Npgsql.Test", "sales");
        using var con = new ProfileDbConnection(listener, inner);
        using var cmd = con.CreateCommand();
        cmd.CommandText = "get_user";
        cmd.CommandType = CommandType.StoredProcedure;
        using var batch = CreateBatch(con, "SELECT 1", "SELECT 2");
        var context = new ProfilerExecutingContext(EventType.ExecuteNonQuery, cmd);
        var batchContext = new BatchProfilerExecutingContext(EventType.BatchExecuteNonQuery, batch);
        Assert.Null(listener.NonQueryExecuting(in context));
        Assert.Null(listener.BatchNonQueryExecuting(in batchContext));

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        listener.NonQueryExecuting(in context);
        listener.BatchNonQueryExecuting(in batchContext);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }
}
