namespace MiniDataProfiler;

using Microsoft.Data.Sqlite;

public sealed class DisposeTests
{
    private static ProfileDbDataSource CreateDataSource(IProfileListener listener, List<string> calls, bool wrapReader = false)
    {
#pragma warning disable CA2000
        var inner = new DisposeRecordingDbDataSource(calls);
#pragma warning restore CA2000
        return new ProfileDbDataSource(listener, inner, new ProfilerOption { WrapDataReader = wrapReader });
    }

    private static ProfileDbConnection CreateConnection(IProfileListener listener, List<string> calls, bool wrapReader = false)
    {
#pragma warning disable CA2000
        var inner = new DisposeRecordingDbConnection(calls);
#pragma warning restore CA2000
        return new ProfileDbConnection(listener, inner, new ProfilerOption { WrapDataReader = wrapReader });
    }

    [Fact]
    public void ConnectionDisposeDisposesInnerConnectionOnce()
    {
        var calls = new List<string>();

        using (var con = CreateConnection(new RecordingListener(), calls))
        {
            con.Disposed += (_, _) => calls.Add("Disposed");
        }

        Assert.Equal(["Connection.Dispose", "Disposed"], calls);
    }

    [Fact]
    public async Task ConnectionDisposeAsyncDisposesInnerConnectionOnce()
    {
        var calls = new List<string>();

        await using (var con = CreateConnection(new RecordingListener(), calls))
        {
            con.Disposed += (_, _) => calls.Add("Disposed");
        }

        Assert.Equal(["Connection.DisposeAsync", "Disposed"], calls);
    }

    [Fact]
    public async Task CommandDisposeAsyncDisposesInnerCommandOnce()
    {
        var calls = new List<string>();
        await using var con = CreateConnection(new RecordingListener(), calls);

        await using (var cmd = con.CreateCommand())
        {
            cmd.Disposed += (_, _) => calls.Add("Disposed");
        }

        Assert.Equal(["Command.DisposeAsync", "Disposed"], calls);
    }

    [Fact]
    public async Task DataSourceCommandDisposeAsyncDisposesInnerCommandOnce()
    {
        var calls = new List<string>();
        await using var ds = CreateDataSource(new RecordingListener(), calls);

        await using (var cmd = ds.CreateCommand())
        {
            cmd.Disposed += (_, _) => calls.Add("Disposed");
        }

        Assert.Equal(["Command.DisposeAsync", "Disposed"], calls);
    }

    [Fact]
    public async Task TransactionDisposeAsyncDisposesInnerTransactionOnce()
    {
        var calls = new List<string>();
        await using var con = CreateConnection(new RecordingListener(), calls);

        await using (await con.BeginTransactionAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
            Assert.Empty(calls);
        }

        Assert.Equal(["Transaction.DisposeAsync"], calls);
    }

    //--------------------------------------------------------------------------------
    // DataSource
    //--------------------------------------------------------------------------------

    [Fact]
    public void DataSourceDisposeDisposesInnerDataSource()
    {
        // Arrange
        var calls = new List<string>();

        // Act
        using (CreateDataSource(new RecordingListener(), calls))
        {
            Assert.Empty(calls);
        }

        // Assert
        Assert.Equal(["DataSource.Dispose(true)"], calls);
    }

    [Fact]
    public async Task DataSourceDisposeAsyncDisposesInnerDataSource()
    {
        // Arrange
        var calls = new List<string>();

        // Act
        await using (CreateDataSource(new RecordingListener(), calls))
        {
            Assert.Empty(calls);
        }

        // Assert
        Assert.Equal(["DataSource.DisposeAsyncCore", "DataSource.Dispose(false)"], calls);
    }

    //--------------------------------------------------------------------------------
    // Batch
    //--------------------------------------------------------------------------------

    [Fact]
    public void BatchDisposeDisposesInnerBatchOnce()
    {
        // Arrange
        var calls = new List<string>();
        using var con = CreateConnection(new RecordingListener(), calls);
        var batch = con.CreateBatch();

        // Act
        batch.Dispose();

        // Assert
        Assert.Equal(["Batch.Dispose"], calls);
    }

    [Fact]
    public async Task BatchDisposeAsyncDisposesInnerBatchOnce()
    {
        // Arrange
        var calls = new List<string>();
        await using var con = CreateConnection(new RecordingListener(), calls);
        var batch = con.CreateBatch();

        // Act
        await batch.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.Equal(["Batch.DisposeAsync"], calls);
    }

    [Fact]
    public async Task DataSourceBatchDisposeAsyncDisposesInnerBatchOnce()
    {
        // Arrange
        var calls = new List<string>();
        await using var ds = CreateDataSource(new RecordingListener(), calls);
        var batch = ds.CreateBatch();

        // Act
        await batch.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.Equal(["Batch.DisposeAsync"], calls);
    }

    //--------------------------------------------------------------------------------
    // Reader
    //--------------------------------------------------------------------------------

    [Fact]
    public void ReaderWrappedDisposeDisposesInnerReader()
    {
        // Arrange
        var listener = new RecordingListener();
        var calls = new List<string>();
        using var con = CreateConnection(listener, calls, wrapReader: true);
        using var batch = con.CreateBatch();
        var reader = batch.ExecuteReader();

        listener.Events.Clear();

        // Act
        reader.Dispose();

        // Assert
        Assert.Equal([nameof(IProfileListener.BatchReaderFinished)], listener.Events);
        Assert.Equal(["Reader.Dispose", "Reader.Close"], calls);
    }

    [Fact]
    public async Task ReaderWrappedDisposeAsyncDisposesInnerReaderOnce()
    {
        // Arrange
        var listener = new RecordingListener();
        var calls = new List<string>();
        await using var con = CreateConnection(listener, calls, wrapReader: true);
        await using var batch = con.CreateBatch();
        var reader = await batch.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        listener.Events.Clear();

        // Act
        await reader.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.Equal([nameof(IProfileListener.BatchReaderFinished)], listener.Events);
        Assert.Equal(["Reader.DisposeAsync"], calls);
    }

    [Fact]
    public void ReaderWrappedCloseDoesNotFireReaderFinished()
    {
        // Arrange
        var listener = new RecordingListener();
#pragma warning disable CA2000
        var sqlite = new SqliteConnection("Data Source=:memory:");
#pragma warning restore CA2000
        using var con = new ProfileDbConnection(listener, sqlite, new ProfilerOption { WrapDataReader = true });
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT 1";
        using var reader = cmd.ExecuteReader();

        listener.Events.Clear();

        // Act
        reader.Close();

        // Assert
        Assert.True(reader.IsClosed);
        Assert.Empty(listener.Events);
    }
}
