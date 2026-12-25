// ReSharper disable ExplicitCallerInfoArgument
namespace MiniDataProfiler;

using System.Diagnostics;

using Microsoft.Data.Sqlite;

using MiniDataProfiler.Listener.OpenTelemetry;

public sealed class OpenTelemetryListenerTests
{
    private const string SourceName = "MiniDataProfiler.Listener.OpenTelemetry";

    private const string RequestSourceName = "Test.Request";

    private static ProfileDbConnection CreateConnection(IProfileListener listener, bool wrapReader)
    {
#pragma warning disable CA2000
        var sqlite = new SqliteConnection("Data Source=:memory:");
        var con = new ProfileDbConnection(listener, sqlite, new ProfilerOption { WrapDataReader = wrapReader });
#pragma warning restore CA2000
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "CREATE TABLE t (id INTEGER PRIMARY KEY, val TEXT)";
        cmd.ExecuteNonQuery();

        using var ins = con.CreateCommand();
        ins.CommandText = "INSERT INTO t VALUES (1, 'v1'), (2, 'v2'), (3, 'v3')";
        ins.ExecuteNonQuery();

        return con;
    }

    [Fact]
    public void ReaderWrappedEmitsSingleActivity()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        // Act
        using (var cmd = con.CreateCommand())
        {
            cmd.CommandText = "SELECT id, val FROM t ORDER BY id";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
            }
        }

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.ExecuteReader), activity.DisplayName);
        Assert.Equal("SELECT id, val FROM t ORDER BY id", activity.GetTagItem("db.query.text"));
        Assert.Equal(3, activity.GetTagItem("db.response.rows_read"));
    }

    [Fact]
    public async Task ReaderAsyncWrappedEmitsSingleActivity()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        await using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        // Act
        await ReadAllAsync(con);

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.ExecuteReaderAsync), activity.DisplayName);
        Assert.Equal(3, activity.GetTagItem("db.response.rows_read"));
    }

    [Fact]
    public async Task ReaderAsyncWrappedNestsSingleChildUnderRequestActivity()
    {
        // Arrange
        using var requestSource = new ActivitySource(RequestSourceName);
        using var recorder = new ActivityRecorder(SourceName, RequestSourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        await using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        // Act
        using (requestSource.StartActivity("GET /api/items", ActivityKind.Server))
        {
            await ReadAllAsync(con);
        }

        // Assert
        Assert.Equal(2, recorder.Activities.Count);

        var request = Assert.Single(recorder.Activities, x => x.DisplayName == "GET /api/items");
        var sql = Assert.Single(recorder.Activities, x => x.DisplayName == nameof(EventType.ExecuteReaderAsync));

        Assert.Equal(request.SpanId, sql.ParentSpanId);
        Assert.Equal(3, sql.GetTagItem("db.response.rows_read"));
    }

    private static async Task ReadAllAsync(ProfileDbConnection con)
    {
#pragma warning disable CA2007
        await using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT id, val FROM t ORDER BY id";

        await using var reader = await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
#pragma warning restore CA2007
        while (await reader.ReadAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }
    }

    [Fact]
    public void ReaderNotWrappedEmitsSingleActivity()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: false);

        recorder.Activities.Clear();

        // Act
        using (var cmd = con.CreateCommand())
        {
            cmd.CommandText = "SELECT id, val FROM t ORDER BY id";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
            }
        }

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.ExecuteReader), activity.DisplayName);
        Assert.Null(activity.GetTagItem("db.response.rows_read"));
    }

    [Fact]
    public void NestedCommandWhileReaderOpenEmitsSeparateActivities()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        // Act
        using (var cmd = con.CreateCommand())
        {
            cmd.CommandText = "SELECT id, val FROM t ORDER BY id";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                using var nested = con.CreateCommand();
                nested.CommandText = "SELECT COUNT(*) FROM t";
                nested.ExecuteScalar();
            }
        }

        // Assert
        Assert.Equal(4, recorder.Activities.Count);
        Assert.Equal(3, recorder.Activities.Count(x => x.DisplayName == nameof(EventType.ExecuteScalar)));

        var readerActivity = Assert.Single(recorder.Activities, x => x.DisplayName == nameof(EventType.ExecuteReader));
        Assert.Equal(3, readerActivity.GetTagItem("db.response.rows_read"));
    }

    [Fact]
    public void ReaderWrappedWithTwoListenersEmitsActivityForEachListener()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener1 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var listener2 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(new ChainListener(listener1, listener2), wrapReader: true);

        recorder.Activities.Clear();

        // Act
        using (var cmd = con.CreateCommand())
        {
            cmd.CommandText = "SELECT id, val FROM t ORDER BY id";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
            }
        }

        // Assert
        Assert.Equal(2, recorder.Activities.Count);
        Assert.All(recorder.Activities, static x => Assert.Equal(3, x.GetTagItem("db.response.rows_read")));
    }

    [Fact]
    public void CommandWithTwoListenersRestoresCurrentActivity()
    {
        // Arrange
        using var requestSource = new ActivitySource(RequestSourceName);
        using var recorder = new ActivityRecorder(SourceName, RequestSourceName);
        using var listener1 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var listener2 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(new ChainListener(listener1, listener2), wrapReader: true);
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT id, val FROM t ORDER BY id";

        using var request = requestSource.StartActivity("GET /api/items", ActivityKind.Server);

        // Act
        cmd.ExecuteScalar();

        // Assert
        Assert.NotNull(request);
        Assert.Same(request, Activity.Current);
    }

    [Fact]
    public void ReaderWrappedWithTwoListenersRestoresCurrentActivity()
    {
        // Arrange
        using var requestSource = new ActivitySource(RequestSourceName);
        using var recorder = new ActivityRecorder(SourceName, RequestSourceName);
        using var listener1 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var listener2 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(new ChainListener(listener1, listener2), wrapReader: true);
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT id, val FROM t ORDER BY id";

        using var request = requestSource.StartActivity("GET /api/items", ActivityKind.Server);

        // Act
        cmd.ExecuteReader().Dispose();

        // Assert
        Assert.NotNull(request);
        Assert.Same(request, Activity.Current);
    }

    [Fact]
    public async Task ParallelCommandsAfterSyncCommandEmitSeparateActivities()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        await using var con = CreateConnection(listener, wrapReader: false);

        recorder.Activities.Clear();

        var pending1 = new TaskCompletionSource();
        await using var con1 = CreatePendingConnection(listener, pending1.Task);
        await using var cmd1 = con1.CreateCommand();
        cmd1.CommandText = "SELECT 1";

        var pending2 = new TaskCompletionSource();
        await using var con2 = CreatePendingConnection(listener, pending2.Task);
        await using var cmd2 = con2.CreateCommand();
        cmd2.CommandText = "SELECT 2";

        // Act
        var task1 = cmd1.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        var task2 = cmd2.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        pending1.SetResult();
        await task1.ConfigureAwait(true);
        pending2.SetResult();
        await task2.ConfigureAwait(true);

        // Assert
        Assert.Equal(["SELECT 1", "SELECT 2"], recorder.Activities.Select(static x => x.GetTagItem("db.query.text")));
    }

    private static ProfileDbConnection CreatePendingConnection(OpenTelemetryListener listener, Task pending)
    {
#pragma warning disable CA2000
        return new ProfileDbConnection(listener, new PendingConnection(pending));
#pragma warning restore CA2000
    }

    [Fact]
    public void ReaderWrappedNestsSingleChildUnderRequestActivity()
    {
        // Arrange
        using var requestSource = new ActivitySource(RequestSourceName);
        using var recorder = new ActivityRecorder(SourceName, RequestSourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        // Act
        using (requestSource.StartActivity("GET /api/items", ActivityKind.Server))
        {
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT id, val FROM t ORDER BY id";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
            }
        }

        // Assert
        Assert.Equal(2, recorder.Activities.Count);

        var request = Assert.Single(recorder.Activities, x => x.DisplayName == "GET /api/items");
        var sql = Assert.Single(recorder.Activities, x => x.DisplayName == nameof(EventType.ExecuteReader));

        Assert.Equal(request.SpanId, sql.ParentSpanId);
        Assert.Equal(3, sql.GetTagItem("db.response.rows_read"));
    }

    [Fact]
    public void ReaderFailedEmitsSingleErrorActivity()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "INVALID SQL";

        // Act & Assert
        Assert.Throws<SqliteException>(cmd.ExecuteReader);

        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
    }

    [Fact]
    public void ReaderWrappedEmitsActivityAfterReaderDisposed()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM t WHERE id <= 2";

        // Act
        using (cmd.ExecuteReader())
        {
            Assert.Empty(recorder.Activities);
        }

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(2, activity.GetTagItem("db.response.rows_affected"));
        Assert.Equal(ActivityStatusCode.Ok, activity.Status);
    }

    [Fact]
    public void NonQueryEmitsRowsAffected()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM t WHERE id <= 2";

        // Act
        cmd.ExecuteNonQuery();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.ExecuteNonQuery), activity.DisplayName);
        Assert.Equal(2, activity.GetTagItem("db.response.rows_affected"));
        Assert.Equal(ActivityStatusCode.Ok, activity.Status);
    }

    [Fact]
    public void ScalarEmitsReturnedValue()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateConnection(listener, wrapReader: true);

        recorder.Activities.Clear();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM t";

        // Act
        cmd.ExecuteScalar();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.ExecuteScalar), activity.DisplayName);
        Assert.Equal(3L, activity.GetTagItem("db.response.returned_value"));
        Assert.Equal(ActivityStatusCode.Ok, activity.Status);
    }

    [Fact]
    public void BatchNonQueryEmitsRowsAffected()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateBatchConnection(listener, failBatch: false);
        using var batch = con.CreateBatch();

        // Act
        batch.ExecuteNonQuery();

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.BatchExecuteNonQuery), activity.DisplayName);
        Assert.Equal(1, activity.GetTagItem("db.response.rows_affected"));
        Assert.Equal(ActivityStatusCode.Ok, activity.Status);
    }

    private static ProfileDbConnection CreateBatchConnection(IProfileListener listener, bool failBatch)
    {
#pragma warning disable CA2000
        return new ProfileDbConnection(listener, new FakeInnerBatchDbConnection(failBatch), new ProfilerOption { WrapDataReader = true });
#pragma warning restore CA2000
    }

    [Fact]
    public void BatchReaderWrappedEmitsActivityAfterReaderDisposed()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateBatchConnection(listener, failBatch: false);
        using var batch = con.CreateBatch();

        // Act
        using (batch.ExecuteReader())
        {
            Assert.Empty(recorder.Activities);
        }

        // Assert
        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(nameof(EventType.BatchExecuteReader), activity.DisplayName);
        Assert.Equal(0, activity.GetTagItem("db.response.rows_affected"));
        Assert.Equal(0, activity.GetTagItem("db.response.rows_read"));
        Assert.Equal(ActivityStatusCode.Ok, activity.Status);
    }

    [Fact]
    public void BatchFailedEmitsSingleErrorActivity()
    {
        // Arrange
        using var recorder = new ActivityRecorder(SourceName);
        using var listener = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateBatchConnection(listener, failBatch: true);
        using var batch = con.CreateBatch();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());

        var activity = Assert.Single(recorder.Activities);
        Assert.Equal(ActivityStatusCode.Error, activity.Status);
    }

    [Fact]
    public void BatchWithTwoListenersRestoresCurrentActivity()
    {
        // Arrange
        using var requestSource = new ActivitySource(RequestSourceName);
        using var recorder = new ActivityRecorder(SourceName, RequestSourceName);
        using var listener1 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var listener2 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateBatchConnection(new ChainListener(listener1, listener2), failBatch: false);
        using var batch = con.CreateBatch();

        using var request = requestSource.StartActivity("GET /api/items", ActivityKind.Server);

        // Act
        batch.ExecuteNonQuery();

        // Assert
        Assert.NotNull(request);
        Assert.Same(request, Activity.Current);
    }

    [Fact]
    public void BatchReaderWrappedWithTwoListenersRestoresCurrentActivity()
    {
        // Arrange
        using var requestSource = new ActivitySource(RequestSourceName);
        using var recorder = new ActivityRecorder(SourceName, RequestSourceName);
        using var listener1 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var listener2 = new OpenTelemetryListener(new OpenTelemetryListenerOption());
        using var con = CreateBatchConnection(new ChainListener(listener1, listener2), failBatch: false);
        using var batch = con.CreateBatch();

        using var request = requestSource.StartActivity("GET /api/items", ActivityKind.Server);

        // Act
        batch.ExecuteReader().Dispose();

        // Assert
        Assert.NotNull(request);
        Assert.Same(request, Activity.Current);
    }
}
