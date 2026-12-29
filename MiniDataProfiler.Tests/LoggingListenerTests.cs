namespace MiniDataProfiler;

using System.Data.Common;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

using MiniDataProfiler.Listener.Logging;

public sealed class LoggingListenerTests
{
    private static void ExecuteBatchScalar(RecordingLogger<LoggingListener> log, LoggingListenerOption option)
    {
        using var inner = new FakeInnerBatchDbConnection();
        using var con = new ProfileDbConnection(new LoggingListener(log, option), inner);
        using var batch = con.CreateBatch();
        var batchCmd = batch.CreateBatchCommand();
        batchCmd.CommandText = "SELECT 1";
        batch.BatchCommands.Add(batchCmd);

        batch.ExecuteScalar();
    }

    [Fact]
    public void BatchScalarWritesStartAndResult()
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener>();

        // Act
        ExecuteBatchScalar(log, new LoggingListenerOption { OutputStartLog = true, OutputParameter = false });

        // Assert
        Assert.Equal(2, log.Messages.Count);
        Assert.Equal("SQL execute. event=[BatchExecuteScalar], sql=[SELECT 1]", log.Messages[0]);
        Assert.StartsWith("SQL executed. elapsed=[", log.Messages[1], StringComparison.Ordinal);
        Assert.EndsWith("], event=[BatchExecuteScalar], result=[1], sql=[SELECT 1]", log.Messages[1], StringComparison.Ordinal);
    }

    [Fact]
    public void BatchScalarWritesNothingWhenDisabledOrBelowThreshold()
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener>();

        // Act
        ExecuteBatchScalar(log, new LoggingListenerOption { OutputFinallyLog = false });
        ExecuteBatchScalar(log, new LoggingListenerOption { ElapsedThreshold = TimeSpan.FromHours(1) });

        // Assert
        Assert.Empty(log.Messages);
    }

    [Fact]
    public void BatchScalarDoesNotWriteResultWhenDisabled()
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener>();

        // Act
        ExecuteBatchScalar(log, new LoggingListenerOption { OutputResult = false, OutputParameter = false });

        // Assert
        Assert.EndsWith("], event=[BatchExecuteScalar], sql=[SELECT 1]", Assert.Single(log.Messages), StringComparison.Ordinal);
    }

    //--------------------------------------------------------------------------------
    // Value
    //--------------------------------------------------------------------------------

    private static string ExecuteScalar(LoggingListenerOption option)
    {
        var log = new RecordingLogger<LoggingListener>();
        using var inner = new SqliteConnection("Data Source=:memory:");
        using var con = new ProfileDbConnection(new LoggingListener(log, option), inner);
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT @value";
        cmd.Parameters.Add(new SqliteParameter("@value", "secret"));

        Assert.Equal("secret", cmd.ExecuteScalar());

        return Assert.Single(log.Messages);
    }

    [Theory]
    [InlineData(false, false, "sql=[SELECT @value]")]
    [InlineData(false, true, "sql=[SELECT @value], parameter=[@value=secret]")]
    [InlineData(true, false, "result=[secret], sql=[SELECT @value]")]
    [InlineData(true, true, "result=[secret], sql=[SELECT @value], parameter=[@value=secret]")]
    public void ScalarWritesOnlySelectedValues(bool outputResult, bool outputParameter, string expected)
    {
        // Act
        var message = ExecuteScalar(new LoggingListenerOption { OutputResult = outputResult, OutputParameter = outputParameter });

        // Assert
        Assert.StartsWith("SQL executed. elapsed=[", message, StringComparison.Ordinal);
        Assert.EndsWith("], event=[ExecuteScalar], " + expected, message, StringComparison.Ordinal);
    }

    [Fact]
    public void ScalarWritesValuesByDefault()
    {
        // Act
        var message = ExecuteScalar(new LoggingListenerOption());

        // Assert
        Assert.EndsWith("], event=[ExecuteScalar], result=[secret], sql=[SELECT @value], parameter=[@value=secret]", message, StringComparison.Ordinal);
    }

    //--------------------------------------------------------------------------------
    // Parameter
    //--------------------------------------------------------------------------------

    private static string ExecuteWithSampleParameters(LoggingListenerOption option)
    {
        var log = new RecordingLogger<LoggingListener>();
        using var cmd = new SqliteCommand();
        SampleParameters.AddTo(cmd);

        new LoggingListener(log, option).NonQueryExecuting(new ProfilerExecutingContext(EventType.ExecuteNonQuery, cmd));

        return Assert.Single(log.Messages);
    }

    [Fact]
    public void ParameterTextIsCultureInvariant()
    {
        // Act
        using var culture = new CultureScope("de-DE");
        var message = ExecuteWithSampleParameters(new LoggingListenerOption { OutputStartLog = true, OutputParameter = true });

        // Assert
        Assert.Equal($"SQL execute. event=[ExecuteNonQuery], sql=[], parameter=[{SampleParameters.ExpectedText}]", message);
    }

    [Fact]
    public void ParameterTextUsesValueSelector()
    {
        // Act
        var message = ExecuteWithSampleParameters(new LoggingListenerOption { OutputStartLog = true, OutputParameter = true, ParameterValueSelector = SampleParameters.MaskExceptText });

        // Assert
        Assert.Equal($"SQL execute. event=[ExecuteNonQuery], sql=[], parameter=[{SampleParameters.ExpectedMaskedText}]", message);
    }

    //--------------------------------------------------------------------------------
    // Message
    //--------------------------------------------------------------------------------

    private static LoggingListenerOption CreateAllOption(bool outputParameter) => new()
    {
        OutputStartLog = true,
        OutputExceptionLog = true,
        OutputResult = true,
        OutputParameter = outputParameter
    };

    private static SqliteCommand CreateCommand()
    {
        var command = new SqliteCommand("SELECT @a, @b");
        command.Parameters.Add(new SqliteParameter("@a", 1));
        command.Parameters.Add(new SqliteParameter("@b", "x"));
        return command;
    }

    private static FakeDbBatch CreateBatch()
    {
        var batch = new FakeDbBatch();
        batch.BatchCommands.Add(new FakeDbBatchCommand { CommandText = "SELECT @a, @b" });
        batch.BatchCommands.Add(new FakeDbBatchCommand { CommandText = "SELECT 1" });
        batch.BatchCommands.Add(new FakeDbBatchCommand { CommandText = "SELECT @c" });
        batch.BatchCommands[0].Parameters.Add(new SqliteParameter("@a", 1));
        batch.BatchCommands[0].Parameters.Add(new SqliteParameter("@b", "x"));
        batch.BatchCommands[2].Parameters.Add(new SqliteParameter("@c", 2));
        return batch;
    }

    private static void NotifyCommand(LoggingListener listener, SqliteCommand command)
    {
        var duration = TimeSpan.FromMilliseconds(12);
        using var reader = new FakeDbDataReader(-1);
        using var affectedReader = new FakeDbDataReader(5);

        listener.NonQueryExecuting(new ProfilerExecutingContext(EventType.ExecuteNonQuery, command));
        listener.ScalarExecuting(new ProfilerExecutingContext(EventType.ExecuteScalar, command));
        listener.ReaderExecuting(new ProfilerExecutingContext(EventType.ExecuteReader, command));
        listener.NonQueryExecuted(new ProfilerExecutedContext<int>(EventType.ExecuteNonQuery, command, 2, duration), null);
        listener.ScalarExecuted(new ProfilerExecutedContext<object?>(EventType.ExecuteScalar, command, 3L, duration), null);
        listener.ReaderExecuted(new ProfilerExecutedContext<DbDataReader>(EventType.ExecuteReader, command, reader, duration), null);
        listener.ReaderExecuted(new ProfilerExecutedContext<DbDataReader>(EventType.ExecuteReader, command, affectedReader, duration), null);
        listener.ReaderFinished(new ProfilerReaderFinishedContext(EventType.ExecuteReader, command, 4, duration), null);
        listener.CommandFailed(new ProfilerFailedContext(EventType.ExecuteReader, command, new InvalidOperationException(), duration), null);
    }

    private static void NotifyBatch(LoggingListener listener, FakeDbBatch batch)
    {
        var duration = TimeSpan.FromMilliseconds(12);
        using var reader = new FakeDbDataReader(-1);
        using var affectedReader = new FakeDbDataReader(5);

        listener.BatchNonQueryExecuting(new BatchProfilerExecutingContext(EventType.BatchExecuteNonQuery, batch));
        listener.BatchScalarExecuting(new BatchProfilerExecutingContext(EventType.BatchExecuteScalar, batch));
        listener.BatchReaderExecuting(new BatchProfilerExecutingContext(EventType.BatchExecuteReader, batch));
        listener.BatchNonQueryExecuted(new BatchProfilerExecutedContext<int>(EventType.BatchExecuteNonQuery, batch, 2, duration), null);
        listener.BatchScalarExecuted(new BatchProfilerExecutedContext<object?>(EventType.BatchExecuteScalar, batch, 3L, duration), null);
        listener.BatchReaderExecuted(new BatchProfilerExecutedContext<DbDataReader>(EventType.BatchExecuteReader, batch, reader, duration), null);
        listener.BatchReaderExecuted(new BatchProfilerExecutedContext<DbDataReader>(EventType.BatchExecuteReader, batch, affectedReader, duration), null);
        listener.BatchReaderFinished(new BatchProfilerReaderFinishedContext(EventType.BatchExecuteReader, batch, 4, duration), null);
        listener.BatchFailed(new BatchProfilerFailedContext(EventType.BatchExecuteReader, batch, new InvalidOperationException(), duration), null);
    }

    private static string[] CreateExpectedMessages(string prefix, string text) =>
    [
        $"SQL execute. event=[{prefix}ExecuteNonQuery], {text}",
        $"SQL execute. event=[{prefix}ExecuteScalar], {text}",
        $"SQL execute. event=[{prefix}ExecuteReader], {text}",
        $"SQL executed. elapsed=[12], event=[{prefix}ExecuteNonQuery], effect=[2], {text}",
        $"SQL executed. elapsed=[12], event=[{prefix}ExecuteScalar], result=[3], {text}",
        $"SQL executed. elapsed=[12], event=[{prefix}ExecuteReader], {text}",
        $"SQL executed. elapsed=[12], event=[{prefix}ExecuteReader], records=[5], {text}",
        $"Reader finished. elapsed=[12], event=[{prefix}ExecuteReader], records=[4], {text}",
        $"SQL exception. elapsed=[12], event=[{prefix}ExecuteReader], {text}"
    ];

    [Theory]
    [InlineData(false, "sql=[SELECT @a, @b]")]
    [InlineData(true, "sql=[SELECT @a, @b], parameter=[@a=1, @b=x]")]
    public void CommandWritesParameterInEveryMessage(bool outputParameter, string text)
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener>();
        using var command = CreateCommand();

        // Act
        NotifyCommand(new LoggingListener(log, CreateAllOption(outputParameter)), command);

        // Assert
        Assert.Equal(CreateExpectedMessages(string.Empty, text), log.Messages);
    }

    [Theory]
    [InlineData(false, "sql=[SELECT @a, @b | SELECT 1 | SELECT @c]")]
    [InlineData(true, "sql=[SELECT @a, @b | SELECT 1 | SELECT @c], parameter=[@a=1, @b=x |  | @c=2]")]
    public void BatchWritesParameterInEveryMessage(bool outputParameter, string text)
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener>();
        using var batch = CreateBatch();

        // Act
        NotifyBatch(new LoggingListener(log, CreateAllOption(outputParameter)), batch);

        // Assert
        Assert.Equal(CreateExpectedMessages("Batch", text), log.Messages);
    }

    [Fact]
    public void BatchScalarWritesParameterWithoutResult()
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener>();
        using var batch = CreateBatch();

        // Act
        new LoggingListener(log, new LoggingListenerOption { OutputResult = false })
            .BatchScalarExecuted(new BatchProfilerExecutedContext<object?>(EventType.BatchExecuteScalar, batch, 3L, TimeSpan.FromMilliseconds(12)), null);

        // Assert
        Assert.Equal(
            "SQL executed. elapsed=[12], event=[BatchExecuteScalar], sql=[SELECT @a, @b | SELECT 1 | SELECT @c], parameter=[@a=1, @b=x |  | @c=2]",
            Assert.Single(log.Messages));
    }

    [Theory]
    [InlineData(LogLevel.Warning, 0, 2)]
    [InlineData(LogLevel.Critical, 0, 0)]
    public void DisabledLevelWritesNothingAndDoesNotReadParameter(LogLevel level, int information, int error)
    {
        // Arrange
        var log = new RecordingLogger<LoggingListener> { MinimumLevel = level };
        var parameters = 0;
        var option = CreateAllOption(outputParameter: true);
        option.ParameterValueSelector = x =>
        {
            parameters++;
            return x.Value;
        };
        using var command = CreateCommand();
        using var batch = CreateBatch();

        // Act
        NotifyCommand(new LoggingListener(log, option), command);
        NotifyBatch(new LoggingListener(log, option), batch);

        // Assert
        Assert.Equal(information, log.Messages.Count(static x => !x.StartsWith("SQL exception.", StringComparison.Ordinal)));
        Assert.Equal(error, log.Messages.Count(static x => x.StartsWith("SQL exception.", StringComparison.Ordinal)));
        Assert.Equal(error == 0 ? 0 : 5, parameters);
    }

    [Fact]
    public void DisabledLevelDoesNotAllocateBatchText()
    {
        // Arrange
        var listener = new LoggingListener(new RecordingLogger<LoggingListener> { MinimumLevel = LogLevel.None }, CreateAllOption(outputParameter: false));
        using var batch = CreateBatch();
        var context = new BatchProfilerExecutingContext(EventType.BatchExecuteNonQuery, batch);
        listener.BatchNonQueryExecuting(in context);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        listener.BatchNonQueryExecuting(in context);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }
}
