namespace MiniDataProfiler.Mocks;

using System.Data.Common;

internal sealed class RecordingListener : IProfileListener
{
    public object? State { get; set; }

    public List<string> Events { get; } = [];

    public List<EventType> EventTypes { get; } = [];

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
        EventTypes.Add(context.EventType);
        return State;
    }

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
        Events.Add(nameof(IProfileListener.NonQueryExecuted));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastNonQueryResult = context.Result;
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.ScalarExecuting));
        EventTypes.Add(context.EventType);
        return State;
    }

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
        Events.Add(nameof(IProfileListener.ScalarExecuted));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastScalarResult = context.Result;
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.ReaderExecuting));
        EventTypes.Add(context.EventType);
        return State;
    }

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
        Events.Add(nameof(IProfileListener.ReaderExecuted));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastExecutedDuration = context.Duration;
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.CommandFailed));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastFailedDuration = context.Duration;
        LastFailedException = context.Exception;
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.CommandFinally));
        EventTypes.Add(context.EventType);
        States.Add(state);
        HasReaders.Add(context.HasReader);
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.ReaderFinished));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastRecordsRead = context.RecordsRead;
        LastReaderFinishedDuration = context.Duration;
        LastReaderFinishedEventType = context.EventType;
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.BatchNonQueryExecuting));
        EventTypes.Add(context.EventType);
        return State;
    }

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchNonQueryExecuted));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastNonQueryResult = context.Result;
    }

    public object? BatchScalarExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.BatchScalarExecuting));
        EventTypes.Add(context.EventType);
        return State;
    }

    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchScalarExecuted));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastExecutedDuration = context.Duration;
        LastScalarResult = context.Result;
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(IProfileListener.BatchReaderExecuting));
        EventTypes.Add(context.EventType);
        return State;
    }

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchReaderExecuted));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastExecutedDuration = context.Duration;
    }

    public void BatchFailed(in BatchProfilerFailedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchFailed));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastFailedDuration = context.Duration;
        LastFailedException = context.Exception;
    }

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchFinally));
        EventTypes.Add(context.EventType);
        States.Add(state);
        HasReaders.Add(context.HasReader);
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
        Events.Add(nameof(IProfileListener.BatchReaderFinished));
        EventTypes.Add(context.EventType);
        States.Add(state);
        LastRecordsRead = context.RecordsRead;
        LastReaderFinishedDuration = context.Duration;
        LastReaderFinishedEventType = context.EventType;
    }
}
