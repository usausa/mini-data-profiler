namespace MiniDataProfiler;

using System.Data.Common;

public interface IProfileListener
{
    object? NonQueryExecuting(in ProfilerExecutingContext context);

    void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state);

    object? ScalarExecuting(in ProfilerExecutingContext context);

    void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state);

    object? ReaderExecuting(in ProfilerExecutingContext context);

    void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state);

    void CommandFailed(in ProfilerFailedContext context, object? state);

    void CommandFinally(in ProfilerFinallyContext context, object? state);

    void ReaderFinished(in ProfilerReaderFinishedContext context, object? state);

    object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context);

    void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state);

    object? BatchScalarExecuting(in BatchProfilerExecutingContext context);

    void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state);

    object? BatchReaderExecuting(in BatchProfilerExecutingContext context);

    void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state);

    void BatchFailed(in BatchProfilerFailedContext context, object? state);

    void BatchFinally(in BatchProfilerFinallyContext context, object? state);

    void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state);
}
