namespace MiniDataProfiler;

using System.Data.Common;

using Microsoft.Data.Sqlite;

public sealed class ListenerStateTests
{
    private static ProfileDbConnection CreateConnection(DbConnection inner, params IProfileListener[] listeners) =>
        new(new ChainListener(listeners), inner, new ProfilerOption { WrapDataReader = true });

    private static ProfileDbConnection CreateConnection(params IProfileListener[] listeners)
    {
#pragma warning disable CA2000
        return CreateConnection(new DisposeRecordingDbConnection([]), listeners);
#pragma warning restore CA2000
    }

    private static ProfileDbDataSource CreateDataSource(params IProfileListener[] listeners)
    {
#pragma warning disable CA2000
        return new ProfileDbDataSource(new ChainListener(listeners), new DisposeRecordingDbDataSource([]), new ProfilerOption { WrapDataReader = true });
#pragma warning restore CA2000
    }

    private static ProfileDbConnection CreateFailCommandConnection(params IProfileListener[] listeners)
    {
#pragma warning disable CA2000
        return CreateConnection(new SqliteConnection("Data Source=:memory:"), listeners);
#pragma warning restore CA2000
    }

    private static ProfileDbConnection CreateFailBatchConnection(params IProfileListener[] listeners)
    {
#pragma warning disable CA2000
        return CreateConnection(new FakeInnerBatchDbConnection(failBatch: true), listeners);
#pragma warning restore CA2000
    }

    private static ProfileDbDataSource CreateFailDataSource(params IProfileListener[] listeners)
    {
#pragma warning disable CA2000
        return new ProfileDbDataSource(new ChainListener(listeners), new FailDbDataSource(), new ProfilerOption { WrapDataReader = true });
#pragma warning restore CA2000
    }

    private static void AssertStates(int count, params RecordingListener[] listeners)
    {
        foreach (var listener in listeners)
        {
            Assert.Equal(Enumerable.Repeat(listener.State, count), listener.States);
        }
    }

    //--------------------------------------------------------------------------------
    // Command
    //--------------------------------------------------------------------------------

    [Fact]
    public void CommandSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var con = CreateConnection(listener1, listener2, listener3);

        // Act
        using var cmd = con.CreateCommand();
        cmd.ExecuteNonQuery();
        cmd.ExecuteScalar();
        cmd.ExecuteReader().Dispose();

        // Assert
        AssertStates(7, listener1, listener2, listener3);
    }

    [Fact]
    public async Task CommandAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var con = CreateConnection(listener1, listener2, listener3);

        // Act
        await using var cmd = con.CreateCommand();
        await cmd.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }

        // Assert
        AssertStates(7, listener1, listener2, listener3);
    }

    [Fact]
    public void DataSourceCommandSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var ds = CreateDataSource(listener1, listener2, listener3);

        // Act
        using var cmd = ds.CreateCommand();
        cmd.ExecuteNonQuery();
        cmd.ExecuteScalar();
        cmd.ExecuteReader().Dispose();

        // Assert
        AssertStates(7, listener1, listener2, listener3);
    }

    [Fact]
    public async Task DataSourceCommandAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var ds = CreateDataSource(listener1, listener2, listener3);

        // Act
        await using var cmd = ds.CreateCommand();
        await cmd.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }

        // Assert
        AssertStates(7, listener1, listener2, listener3);
    }

    [Fact]
    public void CommandFailedSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var con = CreateFailCommandConnection(listener1, listener2, listener3);

        // Act & Assert
        using var cmd = con.CreateCommand();
        Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(cmd.ExecuteReader);
        AssertStates(6, listener1, listener2, listener3);
    }

    [Fact]
    public async Task CommandFailedAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var con = CreateFailCommandConnection(listener1, listener2, listener3);

        // Act & Assert
        await using var cmd = con.CreateCommand();
        await Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteNonQueryAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        AssertStates(6, listener1, listener2, listener3);
    }

    [Fact]
    public void DataSourceCommandFailedSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var ds = CreateFailDataSource(listener1, listener2, listener3);

        // Act & Assert
        using var cmd = ds.CreateCommand();
        Assert.Throws<InvalidOperationException>(() => cmd.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(cmd.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(cmd.ExecuteReader);
        AssertStates(6, listener1, listener2, listener3);
    }

    [Fact]
    public async Task DataSourceCommandFailedAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var ds = CreateFailDataSource(listener1, listener2, listener3);

        // Act & Assert
        await using var cmd = ds.CreateCommand();
        await Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteNonQueryAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        AssertStates(6, listener1, listener2, listener3);
    }

    //--------------------------------------------------------------------------------
    // Batch
    //--------------------------------------------------------------------------------

    [Fact]
    public void BatchSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var con = CreateConnection(listener1, listener2, listener3);

        // Act
        using var batch = con.CreateBatch();
        batch.ExecuteNonQuery();
        batch.ExecuteReader().Dispose();

        // Assert
        AssertStates(5, listener1, listener2, listener3);
    }

    [Fact]
    public async Task BatchAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var con = CreateConnection(listener1, listener2, listener3);

        // Act
        await using var batch = con.CreateBatch();
        await batch.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (await batch.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }

        // Assert
        AssertStates(5, listener1, listener2, listener3);
    }

    [Fact]
    public void DataSourceBatchSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var ds = CreateDataSource(listener1, listener2, listener3);

        // Act
        using var batch = ds.CreateBatch();
        batch.ExecuteNonQuery();
        batch.ExecuteReader().Dispose();

        // Assert
        AssertStates(5, listener1, listener2, listener3);
    }

    [Fact]
    public async Task DataSourceBatchAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var ds = CreateDataSource(listener1, listener2, listener3);

        // Act
        await using var batch = ds.CreateBatch();
        await batch.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (await batch.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }

        // Assert
        AssertStates(5, listener1, listener2, listener3);
    }

    [Fact]
    public void BatchFailedSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var con = CreateFailBatchConnection(listener1, listener2, listener3);

        // Act & Assert
        using var batch = con.CreateBatch();
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());
        AssertStates(4, listener1, listener2, listener3);
    }

    [Fact]
    public async Task BatchFailedAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var con = CreateFailBatchConnection(listener1, listener2, listener3);

        // Act & Assert
        await using var batch = con.CreateBatch();
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteNonQueryAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteReaderAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        AssertStates(4, listener1, listener2, listener3);
    }

    [Fact]
    public void DataSourceBatchFailedSyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        using var ds = CreateFailDataSource(listener1, listener2, listener3);

        // Act & Assert
        using var batch = ds.CreateBatch();
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());
        AssertStates(4, listener1, listener2, listener3);
    }

    [Fact]
    public async Task DataSourceBatchFailedAsyncPassesOwnStateToEachListener()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener();
        var listener3 = new RecordingListener { State = new object() };
        await using var ds = CreateFailDataSource(listener1, listener2, listener3);

        // Act & Assert
        await using var batch = ds.CreateBatch();
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteNonQueryAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteReaderAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        AssertStates(4, listener1, listener2, listener3);
    }

    //--------------------------------------------------------------------------------
    // Throws
    //--------------------------------------------------------------------------------

    [Fact]
    public void OneThrowsOtherReceivesOwnState()
    {
        // Arrange
        var listener = new RecordingListener { State = new object() };
        using var con = CreateConnection(new ThrowingListener(), listener);

        // Act
        using var cmd = con.CreateCommand();
        cmd.ExecuteNonQuery();

        // Assert
        AssertStates(2, listener);
    }
}
