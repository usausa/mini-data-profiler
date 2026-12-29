namespace MiniDataProfiler;

using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;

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
        batch.ExecuteScalar();
        batch.ExecuteReader().Dispose();

        // Assert
        AssertStates(7, listener1, listener2, listener3);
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
        await batch.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (await batch.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }

        // Assert
        AssertStates(7, listener1, listener2, listener3);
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
        batch.ExecuteScalar();
        batch.ExecuteReader().Dispose();

        // Assert
        AssertStates(7, listener1, listener2, listener3);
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
        await batch.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await using (await batch.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true))
        {
        }

        // Assert
        AssertStates(7, listener1, listener2, listener3);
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
        Assert.Throws<InvalidOperationException>(batch.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());
        AssertStates(6, listener1, listener2, listener3);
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
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteReaderAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        AssertStates(6, listener1, listener2, listener3);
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
        Assert.Throws<InvalidOperationException>(batch.ExecuteScalar);
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());
        AssertStates(6, listener1, listener2, listener3);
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
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteReaderAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        AssertStates(6, listener1, listener2, listener3);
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

    //--------------------------------------------------------------------------------
    // Combination
    //--------------------------------------------------------------------------------

    private static void AssertCombinations(int count, Func<RecordingListener[], IProfileListener[]> create)
    {
        var patterns = Enumerable.Range(0, 1 << count).ToArray();
        var sequences =
            from first in patterns
            from second in patterns
            from third in patterns
            select new[] { first, second, third };
        foreach (var sequence in sequences)
        {
            var listeners = Enumerable.Range(0, count).Select(static _ => new RecordingListener()).ToArray();
            using var con = CreateConnection(create(listeners));
            using var cmd = con.CreateCommand();

            foreach (var pattern in sequence)
            {
                for (var i = 0; i < count; i++)
                {
                    listeners[i].State = (pattern & (1 << i)) != 0 ? new object() : null;
                    listeners[i].States.Clear();
                }

                cmd.ExecuteNonQuery();

                AssertStates(2, listeners);
            }
        }
    }

    [Fact]
    public void TwoListenersReceiveOwnStateInAnyCombination() =>
        AssertCombinations(2, static x => [x[0], x[1]]);

    [Fact]
    public void ThreeListenersReceiveOwnStateInAnyCombination() =>
        AssertCombinations(3, static x => [x[0], x[1], x[2]]);

    [Fact]
    public void FirstNestedChainReceivesOwnStateInAnyCombination() =>
        AssertCombinations(3, static x => [new ChainListener(x[0], x[1]), x[2]]);

    [Fact]
    public void LastNestedChainReceivesOwnStateInAnyCombination() =>
        AssertCombinations(3, static x => [x[0], new ChainListener(x[1], x[2])]);

    [Fact]
    public async Task DifferentLengthChainsReceiveOwnState()
    {
        // Arrange
        var listener1 = new RecordingListener { State = new object() };
        var listener2 = new RecordingListener { State = new object() };
        var listener3 = new RecordingListener { State = new object() };
        await using var con1 = CreateConnection(listener1, listener2);
        await using var con2 = CreateConnection(listener1, listener2, listener3);
        await using var cmd1 = con1.CreateCommand();
        await using var cmd2 = con2.CreateCommand();

        // Act
        await Task.Factory.StartNew(
            static x =>
            {
                foreach (var cmd in (DbCommand[])x!)
                {
                    cmd.ExecuteNonQuery();
                }
            },
            new[] { cmd1, cmd2, cmd1 },
            TestContext.Current.CancellationToken,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default).ConfigureAwait(true);

        // Assert
        AssertStates(6, listener1, listener2);
        AssertStates(2, listener3);
    }

    //--------------------------------------------------------------------------------
    // Overlap
    //--------------------------------------------------------------------------------

    [Fact]
    public void CommandWhileReaderOpenKeepsReaderState()
    {
        // Arrange
        var listener1 = new RecordingListener { State = "reader1" };
        var listener2 = new RecordingListener { State = "reader2" };
        using var con = CreateConnection(listener1, listener2);
        using var cmd = con.CreateCommand();

        // Act
        using (cmd.ExecuteReader())
        {
            listener1.State = "command1";
            listener2.State = "command2";
            using var nested = con.CreateCommand();
            nested.ExecuteNonQuery();
        }

        // Assert
        Assert.Equal(["reader1", "reader1", "command1", "command1", "reader1"], listener1.States);
        Assert.Equal(["reader2", "reader2", "command2", "command2", "reader2"], listener2.States);
    }

    [Fact]
    public void BatchWhileReaderOpenKeepsReaderState()
    {
        // Arrange
        var listener1 = new RecordingListener { State = "reader1" };
        var listener2 = new RecordingListener { State = "reader2" };
        using var con = CreateConnection(listener1, listener2);
        using var batch = con.CreateBatch();

        // Act
        using (batch.ExecuteReader())
        {
            listener1.State = "batch1";
            listener2.State = "batch2";
            using var nested = con.CreateBatch();
            nested.ExecuteNonQuery();
        }

        // Assert
        Assert.Equal(["reader1", "reader1", "batch1", "batch1", "reader1"], listener1.States);
        Assert.Equal(["reader2", "reader2", "batch2", "batch2", "reader2"], listener2.States);
    }

    private static PendingConnection CreatePendingConnection(Task pending) => new(pending);

    [Fact]
    public async Task ConcurrentCommandsKeepOwnState()
    {
        // Arrange
        var listener1 = new RecordingListener { State = "first1" };
        var listener2 = new RecordingListener { State = "first2" };
        var pending1 = new TaskCompletionSource();
        var pending2 = new TaskCompletionSource();
        await using var inner1 = CreatePendingConnection(pending1.Task);
        await using var inner2 = CreatePendingConnection(pending2.Task);
        await using var con1 = CreateConnection(inner1, listener1, listener2);
        await using var con2 = CreateConnection(inner2, listener1, listener2);
        await using var cmd1 = con1.CreateCommand();
        await using var cmd2 = con2.CreateCommand();

        // Act
        var task1 = cmd1.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        listener1.State = "second1";
        listener2.State = "second2";
        var task2 = cmd2.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        pending2.SetResult();
        await task2.ConfigureAwait(true);
        pending1.SetResult();
        await task1.ConfigureAwait(true);

        // Assert
        Assert.Equal(["second1", "second1", "first1", "first1"], listener1.States);
        Assert.Equal(["second2", "second2", "first2", "first2"], listener2.States);
    }

    [Fact]
    public async Task ConcurrentReadersKeepOwnState()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var listener = new RecordingListener { State = "first" };
        await using var con = CreateConnection(listener);
        await using var cmd1 = con.CreateCommand();
        await using var cmd2 = con.CreateCommand();

        // Act
        var reader1 = await cmd1.ExecuteReaderAsync(token).ConfigureAwait(true);
        listener.State = "second";
        var reader2 = await cmd2.ExecuteReaderAsync(token).ConfigureAwait(true);
        await reader1.DisposeAsync().ConfigureAwait(true);
        await reader2.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.Equal(["first", "first", "second", "second", "first", "second"], listener.States);
    }

    //--------------------------------------------------------------------------------
    // Allocation
    //--------------------------------------------------------------------------------

    private static ChainListener CreateBothStateChain() =>
        new(new RecordingListener { State = new object() }, new RecordingListener { State = new object() });

    [Fact]
    public void SingleStateIsPassedAsIs()
    {
        // Arrange
        var state = new object();
        var chain = new ChainListener(new RecordingListener(), new RecordingListener { State = state });
        using var cmd = new SqliteCommand();
        var context = new ProfilerExecutingContext(EventType.ExecuteNonQuery, cmd);

        // Act
        var first = chain.NonQueryExecuting(in context);
        var second = chain.NonQueryExecuting(in context);

        // Assert
        Assert.Same(state, first);
        Assert.Same(state, second);
    }

    [Fact]
    public void ArrayStateIsPassedAndKept()
    {
        // Arrange
        var state = new object?[] { "value1", "value2" };
        var listener1 = new RecordingListener();
        var listener2 = new RecordingListener { State = state };
        using var con = CreateConnection(listener1, listener2);

        // Act
        using var cmd = con.CreateCommand();
        cmd.ExecuteNonQuery();

        // Assert
        AssertStates(2, listener1, listener2);
        Assert.Equal(["value1", "value2"], state);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommandFinallyReusesStatesOnlyWithoutReader(bool hasReader)
    {
        // Arrange
        var chain = CreateBothStateChain();
        using var cmd = new SqliteCommand();
        var executing = new ProfilerExecutingContext(EventType.ExecuteReader, cmd);
        var context = new ProfilerFinallyContext(EventType.ExecuteReader, cmd, hasReader);

        // Act
        var states = chain.ReaderExecuting(in executing);
        chain.CommandFinally(in context, states);
        var next = chain.ReaderExecuting(in executing);

        // Assert
        Assert.Equal(!hasReader, ReferenceEquals(states, next));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BatchFinallyReusesStatesOnlyWithoutReader(bool hasReader)
    {
        // Arrange
        var chain = CreateBothStateChain();
        using var batch = new FakeDbBatch();
        var executing = new BatchProfilerExecutingContext(EventType.BatchExecuteReader, batch);
        var context = new BatchProfilerFinallyContext(EventType.BatchExecuteReader, batch, hasReader);

        // Act
        var states = chain.BatchReaderExecuting(in executing);
        chain.BatchFinally(in context, states);
        var next = chain.BatchReaderExecuting(in executing);

        // Assert
        Assert.Equal(!hasReader, ReferenceEquals(states, next));
    }

    [Fact]
    public void ReaderFinishedReusesStates()
    {
        // Arrange
        var chain = CreateBothStateChain();
        using var cmd = new SqliteCommand();
        var executing = new ProfilerExecutingContext(EventType.ExecuteReader, cmd);
        var context = new ProfilerReaderFinishedContext(EventType.ExecuteReader, cmd, 0, TimeSpan.Zero);

        // Act
        var states = chain.ReaderExecuting(in executing);
        chain.ReaderFinished(in context, states);
        var next = chain.ReaderExecuting(in executing);

        // Assert
        Assert.Same(states, next);
    }

    [Fact]
    public void BatchReaderFinishedReusesStates()
    {
        // Arrange
        var chain = CreateBothStateChain();
        using var batch = new FakeDbBatch();
        var executing = new BatchProfilerExecutingContext(EventType.BatchExecuteReader, batch);
        var context = new BatchProfilerReaderFinishedContext(EventType.BatchExecuteReader, batch, 0, TimeSpan.Zero);

        // Act
        var states = chain.BatchReaderExecuting(in executing);
        chain.BatchReaderFinished(in context, states);
        var next = chain.BatchReaderExecuting(in executing);

        // Assert
        Assert.Same(states, next);
    }

    //--------------------------------------------------------------------------------
    // Release
    //--------------------------------------------------------------------------------

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ReadWithState(RecordingListener listener, Func<CommandBehavior, DbDataReader> execute, out DbDataReader reader)
    {
        listener.State = new object();
        var reference = new WeakReference(listener.State);
        reader = execute(CommandBehavior.Default);
        reader.Dispose();
        listener.State = null;
        listener.States.Clear();
        return reference;
    }

    [Fact]
    public void FinishedReaderReleasesState()
    {
        // Arrange
        var listener = new RecordingListener();
        using var con = CreateConnection(listener);
        using var cmd = con.CreateCommand();

        // Act
        var reference = ReadWithState(listener, cmd.ExecuteReader, out var reader);
        GC.Collect();

        // Assert
        Assert.False(reference.IsAlive);
        GC.KeepAlive(reader);
    }

    [Fact]
    public void FinishedBatchReaderReleasesState()
    {
        // Arrange
        var listener = new RecordingListener();
        using var con = CreateConnection(listener);
        using var batch = con.CreateBatch();

        // Act
        var reference = ReadWithState(listener, batch.ExecuteReader, out var reader);
        GC.Collect();

        // Assert
        Assert.False(reference.IsAlive);
        GC.KeepAlive(reader);
    }
}
