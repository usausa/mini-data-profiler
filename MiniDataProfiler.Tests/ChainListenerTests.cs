namespace MiniDataProfiler;

using Microsoft.Data.Sqlite;

public sealed class ChainListenerTests
{
    private static ProfileDbConnection CreateConnection(IProfileListener listener)
    {
#pragma warning disable CA2000
        var sqlite = new SqliteConnection("Data Source=:memory:");
        var con = new ProfileDbConnection(listener, sqlite);
#pragma warning restore CA2000
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "CREATE TABLE t (id INTEGER, val TEXT)";
        cmd.ExecuteNonQuery();

        using var ins = con.CreateCommand();
        ins.CommandText = "INSERT INTO t VALUES (1, 'hello')";
        ins.ExecuteNonQuery();

        return con;
    }

    [Fact]
    public void ChainListenerAllEventsDeliveredToBothListeners()
    {
        // Arrange
        var recorder1 = new RecordingListener();
        var recorder2 = new RecordingListener();
        var chain = new ChainListener(recorder1, recorder2);

        using var con = CreateConnection(chain);

        recorder1.Events.Clear();
        recorder2.Events.Clear();

        // Act
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT val FROM t WHERE id = 1";
        var result = cmd.ExecuteScalar();

        // Assert
        Assert.Equal("hello", result);

        var expected = new[]
        {
            nameof(IProfileListener.ScalarExecuting),
            nameof(IProfileListener.ScalarExecuted),
            nameof(IProfileListener.CommandFinally)
        };

        Assert.Equal(expected, recorder1.Events);
        Assert.Equal(expected, recorder2.Events);
    }

    [Fact]
    public void ChainListenerOneThrowsOtherReceivesEventsAndDbSucceeds()
    {
        // Arrange
        var recorder = new RecordingListener();
        var thrower = new ThrowingListener();
        var chain = new ChainListener(thrower, recorder);

        using var con = CreateConnection(chain);

        recorder.Events.Clear();

        // Act
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT val FROM t WHERE id = 1";
        var result = cmd.ExecuteScalar();

        // Assert
        Assert.Equal("hello", result);

        Assert.Equal(3, recorder.Events.Count);
        Assert.Contains(nameof(IProfileListener.ScalarExecuting), recorder.Events);
        Assert.Contains(nameof(IProfileListener.ScalarExecuted), recorder.Events);
        Assert.Contains(nameof(IProfileListener.CommandFinally), recorder.Events);
    }

    [Fact]
    public void ChainListenerKeepsListenersWhenSourceArrayChanges()
    {
        // Arrange
        var first = new RecordingListener();
        var second = new RecordingListener();
        IProfileListener[] listeners = [first];
        var chain = new ChainListener(listeners);
        listeners[0] = second;
        using var inner = new FakeInnerBatchDbConnection();
        using var con = new ProfileDbConnection(chain, inner);

        // Act
        using var batch = con.CreateBatch();
        batch.ExecuteNonQuery();

        // Assert
        Assert.Equal([nameof(IProfileListener.BatchNonQueryExecuting), nameof(IProfileListener.BatchNonQueryExecuted), nameof(IProfileListener.BatchFinally)], first.Events);
        Assert.Empty(second.Events);
    }

    [Fact]
    public void ChainListenerOneThrowsOtherReceivesBatchScalarEvents()
    {
        // Arrange
        var recorder = new RecordingListener();
        using var inner = new FakeInnerBatchDbConnection();
        using var con = new ProfileDbConnection(new ChainListener(new ThrowingListener(), recorder), inner);

        // Act
        using var batch = con.CreateBatch();
        var result = batch.ExecuteScalar();

        // Assert
        Assert.Equal(1L, result);
        Assert.Equal([nameof(IProfileListener.BatchScalarExecuting), nameof(IProfileListener.BatchScalarExecuted), nameof(IProfileListener.BatchFinally)], recorder.Events);
    }
}
