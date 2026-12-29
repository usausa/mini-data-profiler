namespace MiniDataProfiler;

public sealed class BatchTests
{
    private static FakeInnerBatchDbConnection CreateInnerConnection(bool failBatch) => new(failBatch);

    private static ProfileDbConnection CreateFakeConnection(IProfileListener listener, FakeInnerBatchDbConnection inner) => new(listener, inner);

    [Fact]
    public void FakeBatchNonQuerySyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
#pragma warning disable CA2000
        var innerCon = new FakeInnerBatchDbConnection(failBatch: false);
#pragma warning restore CA2000
        using var profileCon = new ProfileDbConnection(listener, innerCon);
        profileCon.Open();

        listener.Events.Clear();

        // Act
        using var batch = profileCon.CreateBatch();
        var batchCmd = batch.CreateBatchCommand();
        batchCmd.CommandText = "SELECT 1";
        batch.BatchCommands.Add(batchCmd);

        var result = batch.ExecuteNonQuery();

        // Assert
        Assert.Equal(1, result);
        Assert.Equal([nameof(IProfileListener.BatchNonQueryExecuting), nameof(IProfileListener.BatchNonQueryExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.True(listener.LastExecutedDuration >= TimeSpan.Zero);
    }

    [Fact]
    public void FakeBatchFailedEventsAndDuration()
    {
        // Arrange
        var listener = new RecordingListener();
#pragma warning disable CA2000
        var innerCon = new FakeInnerBatchDbConnection(failBatch: true);
#pragma warning restore CA2000
        using var profileCon = new ProfileDbConnection(listener, innerCon);
        profileCon.Open();

        listener.Events.Clear();

        // Act
        using var batch = profileCon.CreateBatch();
        var batchCmd = batch.CreateBatchCommand();
        batchCmd.CommandText = "SELECT 1";
        batch.BatchCommands.Add(batchCmd);

        // Assert
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
        Assert.Equal([nameof(IProfileListener.BatchNonQueryExecuting), nameof(IProfileListener.BatchFailed), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.True(listener.LastFailedDuration >= TimeSpan.Zero);
        Assert.IsType<InvalidOperationException>(listener.LastFailedException);
    }

    [Fact]
    public void FakeBatchScalarSyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerConnection(failBatch: false);
        using var con = CreateFakeConnection(listener, inner);
        using var batch = con.CreateBatch();

        // Act
        var result = batch.ExecuteScalar();

        // Assert
        Assert.Equal(1L, result);
        Assert.Equal(1L, listener.LastScalarResult);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchScalarExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalar, 3), listener.EventTypes);
    }

    [Fact]
    public async Task FakeBatchScalarAsyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var inner = CreateInnerConnection(failBatch: false);
        await using var con = CreateFakeConnection(listener, inner);
        await using var batch = con.CreateBatch();

        // Act
        var result = await batch.ExecuteScalarAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal(1L, result);
        Assert.Equal(1L, listener.LastScalarResult);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchScalarExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalarAsync, 3), listener.EventTypes);
    }

    [Fact]
    public void FakeBatchScalarFailedSyncEvents()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerConnection(failBatch: true);
        using var con = CreateFakeConnection(listener, inner);
        using var batch = con.CreateBatch();

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(batch.ExecuteScalar);
        Assert.Same(ex, listener.LastFailedException);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchFailed), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalar, 3), listener.EventTypes);
    }

    [Fact]
    public async Task FakeBatchScalarFailedAsyncEvents()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var inner = CreateInnerConnection(failBatch: true);
        await using var con = CreateFakeConnection(listener, inner);
        await using var batch = con.CreateBatch();

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => batch.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        Assert.Same(ex, listener.LastFailedException);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchFailed), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteScalarAsync, 3), listener.EventTypes);
    }

    [Fact]
    public async Task FakeBatchNonQueryAsyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var inner = CreateInnerConnection(failBatch: false);
        await using var con = CreateFakeConnection(listener, inner);
        await using var batch = con.CreateBatch();

        // Act
        var result = await batch.ExecuteNonQueryAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal(1, result);
        Assert.Equal(1, listener.LastNonQueryResult);
        Assert.Equal([nameof(IProfileListener.BatchNonQueryExecuting), nameof(IProfileListener.BatchNonQueryExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteNonQueryAsync, 3), listener.EventTypes);
    }

    [Fact]
    public void FakeBatchReaderSyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerConnection(failBatch: false);
        using var con = CreateFakeConnection(listener, inner);
        using var batch = con.CreateBatch();

        // Act
        using (var reader = batch.ExecuteReader())
        {
            Assert.IsType<FakeDbDataReader>(reader);
        }

        // Assert
        Assert.Equal([nameof(IProfileListener.BatchReaderExecuting), nameof(IProfileListener.BatchReaderExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteReader, 3), listener.EventTypes);
    }

    [Fact]
    public async Task FakeBatchReaderAsyncEventsAndResult()
    {
        // Arrange
        var listener = new RecordingListener();
        await using var inner = CreateInnerConnection(failBatch: false);
        await using var con = CreateFakeConnection(listener, inner);
        await using var batch = con.CreateBatch();

        // Act
        var reader = await batch.ExecuteReaderAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        await reader.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.IsType<FakeDbDataReader>(reader);
        Assert.Equal([nameof(IProfileListener.BatchReaderExecuting), nameof(IProfileListener.BatchReaderExecuted), nameof(IProfileListener.BatchFinally)], listener.Events);
        Assert.Equal(Enumerable.Repeat(EventType.BatchExecuteReaderAsync, 3), listener.EventTypes);
    }

    private static ProfileDbConnection CreateWrapReaderConnection(IProfileListener listener, FakeInnerBatchDbConnection inner) =>
        new(listener, inner, new ProfilerOption { WrapDataReader = true });

    [Fact]
    public void FakeBatchReaderWrappedSyncFiresReaderFinishedAfterDispose()
    {
        // Arrange
        var listener = new RecordingListener();
        using var inner = CreateInnerConnection(failBatch: false);
        using var con = CreateWrapReaderConnection(listener, inner);
        using var batch = con.CreateBatch();
        ((FakeDbBatch)((ProfileDbBatch)batch).InnerBatch).Rows = 3;

        // Act
        using (var reader = batch.ExecuteReader())
        {
            while (reader.Read())
            {
            }

            Assert.DoesNotContain(nameof(IProfileListener.BatchReaderFinished), listener.Events);
        }

        // Assert
        Assert.Equal(nameof(IProfileListener.BatchReaderFinished), listener.Events[^1]);
        Assert.Equal(3, listener.LastRecordsRead);
        Assert.Equal(EventType.BatchExecuteReader, listener.LastReaderFinishedEventType);
    }

    [Fact]
    public async Task FakeBatchReaderWrappedAsyncFiresReaderFinishedAfterDispose()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var listener = new RecordingListener();
        await using var inner = CreateInnerConnection(failBatch: false);
        await using var con = CreateWrapReaderConnection(listener, inner);
        await using var batch = con.CreateBatch();
        ((FakeDbBatch)((ProfileDbBatch)batch).InnerBatch).Rows = 3;

        // Act
        var reader = await batch.ExecuteReaderAsync(token).ConfigureAwait(true);
        while (await reader.ReadAsync(token).ConfigureAwait(true))
        {
        }

        Assert.DoesNotContain(nameof(IProfileListener.BatchReaderFinished), listener.Events);
        await reader.DisposeAsync().ConfigureAwait(true);

        // Assert
        Assert.Equal(nameof(IProfileListener.BatchReaderFinished), listener.Events[^1]);
        Assert.Equal(3, listener.LastRecordsRead);
        Assert.Equal(EventType.BatchExecuteReaderAsync, listener.LastReaderFinishedEventType);
    }
}
