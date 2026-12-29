namespace Example.Batch;

using System.Data.Common;

using MiniDataProfiler;

internal sealed class RecordingListener : IProfileListener
{
    public List<string> Events { get; } = [];

    public int LastRecordsRead { get; private set; }

    public void Clear()
    {
        Events.Clear();
        LastRecordsRead = 0;
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(BatchNonQueryExecuting));
        return null;
    }

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state) => Events.Add(nameof(BatchNonQueryExecuted));

    public object? BatchScalarExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(BatchScalarExecuting));
        return null;
    }

    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state) => Events.Add(nameof(BatchScalarExecuted));

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
        Events.Add(nameof(BatchReaderExecuting));
        return null;
    }

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state) => Events.Add(nameof(BatchReaderExecuted));

    public void BatchFailed(in BatchProfilerFailedContext context, object? state) => Events.Add(nameof(BatchFailed));

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state) => Events.Add(nameof(BatchFinally));

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
        LastRecordsRead = context.RecordsRead;
        Events.Add(nameof(BatchReaderFinished));
    }

    public object? NonQueryExecuting(in ProfilerExecutingContext context) => null;

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context) => null;

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context) => null;

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
    }
}

internal sealed class Verifier
{
    public bool AllPassed { get; private set; } = true;

    public void Check(string name, bool passed, string detail)
    {
        if (!passed)
        {
            AllPassed = false;
        }

        Console.WriteLine($"  [{(passed ? "PASS" : "FAIL")}] {name}: {detail}");
    }
}
