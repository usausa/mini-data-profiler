namespace MiniDataProfiler.Mocks;

using System.Data.Common;

internal sealed class ThrowingListener : IProfileListener
{
    public object NonQueryExecuting(in ProfilerExecutingContext context) => throw new InvalidOperationException("ThrowingListener");
    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public object ScalarExecuting(in ProfilerExecutingContext context) => throw new InvalidOperationException("ThrowingListener");
    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public object ReaderExecuting(in ProfilerExecutingContext context) => throw new InvalidOperationException("ThrowingListener");
    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public void CommandFailed(in ProfilerFailedContext context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public void CommandFinally(in ProfilerFinallyContext context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public object BatchNonQueryExecuting(in BatchProfilerExecutingContext context) => throw new InvalidOperationException("ThrowingListener");
    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public object BatchScalarExecuting(in BatchProfilerExecutingContext context) => throw new InvalidOperationException("ThrowingListener");
    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public object BatchReaderExecuting(in BatchProfilerExecutingContext context) => throw new InvalidOperationException("ThrowingListener");
    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public void BatchFailed(in BatchProfilerFailedContext context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public void BatchFinally(in BatchProfilerFinallyContext context, object? state) => throw new InvalidOperationException("ThrowingListener");
    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state) => throw new InvalidOperationException("ThrowingListener");
}
