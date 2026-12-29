namespace MiniDataProfiler;

using System.Data.Common;
using System.Diagnostics;

internal sealed class RootListener : IProfileListener
{
    private readonly IProfileListener listener;

    private RootListener(IProfileListener listener)
    {
        this.listener = listener;
    }

    public static IProfileListener Wrap(IProfileListener listener) =>
        listener is RootListener ? listener : new RootListener(listener);

    private void ReportError(string method, Exception ex) =>
        Trace.TraceError("Profile listener error. type=[{0}], method=[{1}], exception=[{2}]", listener.GetType().Name, method, ex);

    public object? NonQueryExecuting(in ProfilerExecutingContext context)
    {
#pragma warning disable CA1031
        try
        {
            return listener.NonQueryExecuting(in context);
        }
        catch (Exception ex)
        {
            ReportError(nameof(NonQueryExecuting), ex);
            return null;
        }
#pragma warning restore CA1031
    }

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.NonQueryExecuted(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(NonQueryExecuted), ex);
        }
#pragma warning restore CA1031
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context)
    {
#pragma warning disable CA1031
        try
        {
            return listener.ScalarExecuting(in context);
        }
        catch (Exception ex)
        {
            ReportError(nameof(ScalarExecuting), ex);
            return null;
        }
#pragma warning restore CA1031
    }

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.ScalarExecuted(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(ScalarExecuted), ex);
        }
#pragma warning restore CA1031
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context)
    {
#pragma warning disable CA1031
        try
        {
            return listener.ReaderExecuting(in context);
        }
        catch (Exception ex)
        {
            ReportError(nameof(ReaderExecuting), ex);
            return null;
        }
#pragma warning restore CA1031
    }

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.ReaderExecuted(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(ReaderExecuted), ex);
        }
#pragma warning restore CA1031
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.CommandFailed(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(CommandFailed), ex);
        }
#pragma warning restore CA1031
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.CommandFinally(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(CommandFinally), ex);
        }
#pragma warning restore CA1031
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.ReaderFinished(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(ReaderFinished), ex);
        }
#pragma warning restore CA1031
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
#pragma warning disable CA1031
        try
        {
            return listener.BatchNonQueryExecuting(in context);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchNonQueryExecuting), ex);
            return null;
        }
#pragma warning restore CA1031
    }

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.BatchNonQueryExecuted(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchNonQueryExecuted), ex);
        }
#pragma warning restore CA1031
    }

    public object? BatchScalarExecuting(in BatchProfilerExecutingContext context)
    {
#pragma warning disable CA1031
        try
        {
            return listener.BatchScalarExecuting(in context);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchScalarExecuting), ex);
            return null;
        }
#pragma warning restore CA1031
    }

    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.BatchScalarExecuted(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchScalarExecuted), ex);
        }
#pragma warning restore CA1031
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
#pragma warning disable CA1031
        try
        {
            return listener.BatchReaderExecuting(in context);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchReaderExecuting), ex);
            return null;
        }
#pragma warning restore CA1031
    }

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.BatchReaderExecuted(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchReaderExecuted), ex);
        }
#pragma warning restore CA1031
    }

    public void BatchFailed(in BatchProfilerFailedContext context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.BatchFailed(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchFailed), ex);
        }
#pragma warning restore CA1031
    }

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.BatchFinally(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchFinally), ex);
        }
#pragma warning restore CA1031
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
#pragma warning disable CA1031
        try
        {
            listener.BatchReaderFinished(in context, state);
        }
        catch (Exception ex)
        {
            ReportError(nameof(BatchReaderFinished), ex);
        }
#pragma warning restore CA1031
    }
}
