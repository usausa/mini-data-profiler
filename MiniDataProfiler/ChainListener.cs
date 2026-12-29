namespace MiniDataProfiler;

using System.Data.Common;
using System.Diagnostics;
using System.Runtime.CompilerServices;

public sealed class ChainListener : IProfileListener
{
    [ThreadStatic]
    private static object?[]? cachedStates;

    private readonly IProfileListener[] listeners;

    private int stateOwner = -1;

    public ChainListener(params IProfileListener[] listeners)
    {
        this.listeners = [.. listeners];
    }

    public ChainListener(IEnumerable<IProfileListener> listeners)
    {
        this.listeners = [.. listeners];
    }

    private object AddState(object? current, int index, object state)
    {
        if ((current is null) && (AsStates(state) is null) && TryOwnState(index))
        {
            return state;
        }

        var states = AsStates(current);
        if (states is null)
        {
            states = RentStates(listeners.Length);
            if (current is not null)
            {
                states[stateOwner] = current;
            }
        }

        states[index] = state;
        return states;
    }

    private bool TryOwnState(int index)
    {
        var owner = stateOwner;
        if (owner < 0)
        {
            owner = Interlocked.CompareExchange(ref stateOwner, index, -1);
        }

        return (owner < 0) || (owner == index);
    }

    private object? GetState(object? state, int index)
    {
        var states = AsStates(state);
        if (states is not null)
        {
            return states[index];
        }

        return index == stateOwner ? state : null;
    }

    private static object?[]? AsStates(object? state) =>
        state?.GetType() == typeof(object[]) ? Unsafe.As<object?[]>(state) : null;

    private static object?[] RentStates(int length)
    {
        var states = cachedStates;
        if ((states is null) || (states.Length < length))
        {
            return new object?[length];
        }

        cachedStates = null;
        return states;
    }

    private static void ReturnStates(object? state)
    {
        var states = AsStates(state);
        if (states is not null)
        {
            Array.Clear(states);
            cachedStates = states;
        }
    }

    private static void ReportError(IProfileListener listener, string method, Exception ex) =>
        Trace.TraceError("Profile listener error. type=[{0}], method=[{1}], exception=[{2}]", listener.GetType().Name, method, ex);

    public object? NonQueryExecuting(in ProfilerExecutingContext context)
    {
        object? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].NonQueryExecuting(in context);
                if (state is not null)
                {
                    states = AddState(states, i, state);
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].NonQueryExecuted(in context, GetState(state, i));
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
        object? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].ScalarExecuting(in context);
                if (state is not null)
                {
                    states = AddState(states, i, state);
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].ScalarExecuted(in context, GetState(state, i));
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
        object? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].ReaderExecuting(in context);
                if (state is not null)
                {
                    states = AddState(states, i, state);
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].ReaderExecuted(in context, GetState(state, i));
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].CommandFailed(in context, GetState(state, i));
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
        for (var i = listeners.Length - 1; i >= 0; i--)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].CommandFinally(in context, GetState(state, i));
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(CommandFinally), ex);
            }
#pragma warning restore CA1031
        }

        if (!context.HasReader)
        {
            ReturnStates(state);
        }
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
        for (var i = listeners.Length - 1; i >= 0; i--)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].ReaderFinished(in context, GetState(state, i));
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(ReaderFinished), ex);
            }
#pragma warning restore CA1031
        }

        ReturnStates(state);
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
        object? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].BatchNonQueryExecuting(in context);
                if (state is not null)
                {
                    states = AddState(states, i, state);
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchNonQueryExecuted(in context, GetState(state, i));
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchNonQueryExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public object? BatchScalarExecuting(in BatchProfilerExecutingContext context)
    {
        object? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].BatchScalarExecuting(in context);
                if (state is not null)
                {
                    states = AddState(states, i, state);
                }
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchScalarExecuting), ex);
            }
#pragma warning restore CA1031
        }

        return states;
    }

    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state)
    {
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchScalarExecuted(in context, GetState(state, i));
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchScalarExecuted), ex);
            }
#pragma warning restore CA1031
        }
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
        object? states = null;
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                var state = listeners[i].BatchReaderExecuting(in context);
                if (state is not null)
                {
                    states = AddState(states, i, state);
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchReaderExecuted(in context, GetState(state, i));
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
        for (var i = 0; i < listeners.Length; i++)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchFailed(in context, GetState(state, i));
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
        for (var i = listeners.Length - 1; i >= 0; i--)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchFinally(in context, GetState(state, i));
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchFinally), ex);
            }
#pragma warning restore CA1031
        }

        if (!context.HasReader)
        {
            ReturnStates(state);
        }
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
        for (var i = listeners.Length - 1; i >= 0; i--)
        {
#pragma warning disable CA1031
            try
            {
                listeners[i].BatchReaderFinished(in context, GetState(state, i));
            }
            catch (Exception ex)
            {
                ReportError(listeners[i], nameof(BatchReaderFinished), ex);
            }
#pragma warning restore CA1031
        }

        ReturnStates(state);
    }
}
