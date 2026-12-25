namespace MiniDataProfiler;

using System.Data.Common;
using System.Diagnostics;

public sealed class ChainListener : IProfileListener
{
    private readonly IProfileListener[] listeners;

    public ChainListener(params IProfileListener[] listeners)
    {
        this.listeners = listeners;
    }

    public ChainListener(IEnumerable<IProfileListener> listeners)
    {
        this.listeners = [.. listeners];
    }

    private static void ReportError(IProfileListener listener, string method, Exception ex) =>
        Trace.TraceError("Profile listener error. type=[{0}], method=[{1}], exception=[{2}]", listener.GetType().Name, method, ex);

    public object? NonQueryExecuting(in ProfilerExecutingContext context)
    {
        object?[]? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].NonQueryExecuting(in context);
                if (state is not null)
                {
                    states ??= new object?[listeners.Length];
                    states[i] = state;
                }
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(NonQueryExecuting), ex);
            }
#pragma warning restore CA1031
        }

        return states;
    }

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].NonQueryExecuted(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(NonQueryExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context)
    {
        object?[]? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].ScalarExecuting(in context);
                if (state is not null)
                {
                    states ??= new object?[listeners.Length];
                    states[i] = state;
                }
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(ScalarExecuting), ex);
            }
#pragma warning restore CA1031
        }

        return states;
    }

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].ScalarExecuted(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(ScalarExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context)
    {
        object?[]? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].ReaderExecuting(in context);
                if (state is not null)
                {
                    states ??= new object?[listeners.Length];
                    states[i] = state;
                }
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(ReaderExecuting), ex);
            }
#pragma warning restore CA1031
        }

        return states;
    }

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].ReaderExecuted(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(ReaderExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].CommandFailed(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(CommandFailed), ex);
            }
#pragma warning restore CA1031
        }
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].CommandFinally(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(CommandFinally), ex);
            }
#pragma warning restore CA1031
        }
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].ReaderFinished(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(ReaderFinished), ex);
            }
#pragma warning restore CA1031
        }
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
        object?[]? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].BatchNonQueryExecuting(in context);
                if (state is not null)
                {
                    states ??= new object?[listeners.Length];
                    states[i] = state;
                }
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchNonQueryExecuting), ex);
            }
#pragma warning restore CA1031
        }

        return states;
    }

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchNonQueryExecuted(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchNonQueryExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
        object?[]? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].BatchReaderExecuting(in context);
                if (state is not null)
                {
                    states ??= new object?[listeners.Length];
                    states[i] = state;
                }
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchReaderExecuting), ex);
            }
#pragma warning restore CA1031
        }

        return states;
    }

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchReaderExecuted(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchReaderExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public void BatchFailed(in BatchProfilerFailedContext context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchFailed(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchFailed), ex);
            }
#pragma warning restore CA1031
        }
    }

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchFinally(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchFinally), ex);
            }
#pragma warning restore CA1031
        }
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
        var states = (object?[]?)state;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchReaderFinished(in context, states?[i]);
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchReaderFinished), ex);
            }
#pragma warning restore CA1031
        }
    }
}
