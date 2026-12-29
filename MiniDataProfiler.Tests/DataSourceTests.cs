namespace MiniDataProfiler;

using System.Data.Common;

using Microsoft.Data.Sqlite;

public sealed class DataSourceTests
{
    private static ProfileDbDataSource CreateDataSource(IProfileListener listener)
    {
#pragma warning disable CA2000
        var fake = new FakeDbDataSource("Data Source=:memory:");
#pragma warning restore CA2000
        return new ProfileDbDataSource(listener, fake);
    }

    //--------------------------------------------------------------------------------
    // Connection
    //--------------------------------------------------------------------------------

    [Fact]
    public void CreateConnectionNonQuerySyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var ds = CreateDataSource(listener);

        using var con = ds.CreateConnection();
        con.Open();

        using var setup = con.CreateCommand();
        setup.CommandText = "CREATE TABLE t (id INTEGER, val TEXT); INSERT INTO t VALUES (1, 'hello')";
        setup.ExecuteNonQuery();

        listener.Events.Clear();

        // Act
        using var cmd = con.CreateCommand();
        cmd.CommandText = "INSERT INTO t VALUES (2, 'world')";
        var result = cmd.ExecuteNonQuery();

        // Assert
        Assert.Equal(1, result);
        Assert.Contains(nameof(IProfileListener.NonQueryExecuting), listener.Events);
        Assert.Contains(nameof(IProfileListener.NonQueryExecuted), listener.Events);
        Assert.Contains(nameof(IProfileListener.CommandFinally), listener.Events);
    }

    //--------------------------------------------------------------------------------
    // Command
    //--------------------------------------------------------------------------------

    [Fact]
    public void DataSourceCommandNonQuerySyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var ds = CreateDataSource(listener);

        using var profileCon = ds.CreateConnection();
        profileCon.Open();

        using var createTable = profileCon.CreateCommand();
        createTable.CommandText = "CREATE TABLE dstest (id INTEGER, val TEXT)";
        createTable.ExecuteNonQuery();

        listener.Events.Clear();

        // Act
        using var cmd = profileCon.CreateCommand();
        cmd.CommandText = "INSERT INTO dstest VALUES (1, 'data')";
        var result = cmd.ExecuteNonQuery();

        // Assert
        Assert.Equal(1, result);
        Assert.Contains(nameof(IProfileListener.NonQueryExecuting), listener.Events);
        Assert.Contains(nameof(IProfileListener.NonQueryExecuted), listener.Events);
        Assert.Contains(nameof(IProfileListener.CommandFinally), listener.Events);
    }

    [Fact]
    public void DataSourceCommandScalarSyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var ds = CreateDataSource(listener);

        using var con = ds.CreateConnection();
        con.Open();

        using var setup = con.CreateCommand();
        setup.CommandText = "CREATE TABLE sc (id INTEGER, val TEXT); INSERT INTO sc VALUES (1, 'hello')";
        setup.ExecuteNonQuery();

        listener.Events.Clear();

        // Act
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT val FROM sc WHERE id = 1";
        var result = cmd.ExecuteScalar();

        // Assert
        Assert.Equal("hello", result);
        Assert.Contains(nameof(IProfileListener.ScalarExecuting), listener.Events);
        Assert.Contains(nameof(IProfileListener.ScalarExecuted), listener.Events);
    }

    [Fact]
    public void DataSourceCommandReaderSyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var ds = CreateDataSource(listener);

        using var con = ds.CreateConnection();
        con.Open();

        using var setup = con.CreateCommand();
        setup.CommandText = "CREATE TABLE rd (id INTEGER, val TEXT); INSERT INTO rd VALUES (1, 'hello')";
        setup.ExecuteNonQuery();

        listener.Events.Clear();

        // Act
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT id, val FROM rd WHERE id = 1";
        using var reader = cmd.ExecuteReader();

        // Assert
        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.Equal("hello", reader.GetString(1));
        Assert.Contains(nameof(IProfileListener.ReaderExecuting), listener.Events);
        Assert.Contains(nameof(IProfileListener.ReaderExecuted), listener.Events);
    }

    [Fact]
    public void DataSourceCommandFailedEventsAndDuration()
    {
        // Arrange
        var listener = new RecordingListener();
        using var ds = CreateDataSource(listener);

        using var con = ds.CreateConnection();
        con.Open();

        listener.Events.Clear();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT * FROM nonexistent_table";

        // Act & Assert
        Assert.Throws<SqliteException>(cmd.ExecuteScalar);

        Assert.Contains(nameof(IProfileListener.ScalarExecuting), listener.Events);
        Assert.Contains(nameof(IProfileListener.CommandFailed), listener.Events);
        Assert.Contains(nameof(IProfileListener.CommandFinally), listener.Events);
        Assert.True(listener.LastFailedDuration >= TimeSpan.Zero);
        Assert.IsType<SqliteException>(listener.LastFailedException);
    }

    [Fact]
    public async Task DataSourceCommandScalarAsyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var ds = CreateDataSource(listener);

        await using var con = ds.CreateConnection();
        await con.OpenAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        await using var setup = con.CreateCommand();
        setup.CommandText = "CREATE TABLE sca (id INTEGER, val TEXT); INSERT INTO sca VALUES (1, 'async')";
        await setup.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        listener.Events.Clear();

        // Act
        await using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT val FROM sca WHERE id = 1";
        var result = await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal("async", result);
        Assert.Contains(nameof(IProfileListener.ScalarExecuting), listener.Events);
        Assert.Contains(nameof(IProfileListener.ScalarExecuted), listener.Events);
    }

    //--------------------------------------------------------------------------------
    // Batch
    //--------------------------------------------------------------------------------

    private static DbDataSource CreateInnerDataSource(bool failBatch) =>
        failBatch ? new FailDbDataSource() : new DisposeRecordingDbDataSource([]);

    private static ProfileDbDataSource CreateBatchDataSource(IProfileListener listener, DbDataSource inner) => new(listener, inner);

    [Fact]
    public void DataSourceBatchScalarSyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerDataSource(failBatch: false);
        using var ds = CreateBatchDataSource(listener, inner);
        using var batch = ds.CreateBatch();

        // Act
        var result = batch.ExecuteScalar();

        // Assert
        Assert.Equal(1L, result);
        Assert.Equal(1L, listener.LastScalarResult);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchScalarExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalar, 3), listener.EventTypes);
    }

    [Fact]
    public async Task DataSourceBatchScalarAsyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var inner = CreateInnerDataSource(failBatch: false);
        await using var ds = CreateBatchDataSource(listener, inner);
        await using var batch = ds.CreateBatch();

        // Act
        var result = await batch.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal(1L, result);
        Assert.Equal(1L, listener.LastScalarResult);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchScalarExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalarAsync, 3), listener.EventTypes);
    }

    [Fact]
    public void DataSourceBatchScalarFailedSyncEvents()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerDataSource(failBatch: true);
        using var ds = CreateBatchDataSource(listener, inner);
        using var batch = ds.CreateBatch();

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(batch.ExecuteScalar);
        Assert.Same(ex, listener.LastFailedException);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchFailed), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalar, 3), listener.EventTypes);
    }

    [Fact]
    public async Task DataSourceBatchScalarFailedAsyncEvents()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var inner = CreateInnerDataSource(failBatch: true);
        await using var ds = CreateBatchDataSource(listener, inner);
        await using var batch = ds.CreateBatch();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        Assert.Same(ex, listener.LastFailedException);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchFailed), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalarAsync, 3), listener.EventTypes);
    }
}
