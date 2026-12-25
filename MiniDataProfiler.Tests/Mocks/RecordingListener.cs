namespace MiniDataProfiler.Mocks;

using System.Data.Common;

internal sealed class RecordingListener : IProfileListener
{
    public object? State { get; init; }

    public List<string> Events { get; } = [];

    public List<object?> States { get; } = [];

    public List<bool> HasReaders { get; } = [];

    public TimeSpan LastExecutedDuration { get; private set; }

    public object? LastScalarResult { get; private set; }

    public int LastNonQueryResult { get; private set; }

    public TimeSpan LastFailedDuration { get; private set; }

    public Exception? LastFailedException { get; private set; }

    public int LastRecordsRead { get; private set; }

    public TimeSpan LastReaderFinishedDuration { get; private set; }

    public EventType LastReaderFinishedEventType { get; private set; }

    public object? NonQueryExecuting(in ProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.NonQueryExecuting));
        return State;
    }

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
        Events.Add(nameof(IProfileListener.NonQueryExecuted));
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastNonQueryResult = context.Result;
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.ScalarExecuting));
        return State;
    }

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
        Events.Add(nameof(IProfileListener.ScalarExecuted));
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastScalarResult = context.Result;
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.ReaderExecuting));
        return State;
    }

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
        Events.Add(nameof(IProfileListener.ReaderExecuted));
        States.Add(state);
        LastExecutedDuration = context.Duration;
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.CommandFailed));
        States.Add(state);
        LastFailedDuration = context.Duration;
        LastFailedException = context.Exception;
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.CommandFinally));
        States.Add(state);
        HasReaders.Add(context.HasReader);
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.ReaderFinished));
        States.Add(state);
        LastRecordsRead = context.RecordsRead;
        LastReaderFinishedDuration = context.Duration;
        LastReaderFinishedEventType = context.EventType;
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.BatchNonQueryExecuting));
        return State;
    }

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchNonQueryExecuted));
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastNonQueryResult = context.Result;
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.BatchReaderExecuting));
        return State;
    }

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchReaderExecuted));
        States.Add(state);
        LastExecutedDuration = context.Duration;
    }

    public void BatchFailed(in BatchProfilerFailedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchFailed));
        States.Add(state);
        LastFailedDuration = context.Duration;
        LastFailedException = context.Exception;
    }

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchFinally));
        States.Add(state);
        HasReaders.Add(context.HasReader);
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchReaderFinished));
        States.Add(state);
        LastRecordsRead = context.RecordsRead;
        LastReaderFinishedDuration = context.Duration;
        LastReaderFinishedEventType = context.EventType;
    }
}
