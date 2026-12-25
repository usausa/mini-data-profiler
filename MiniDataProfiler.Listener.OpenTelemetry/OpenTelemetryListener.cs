namespace MiniDataProfiler.Listener.OpenTelemetry;

using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

public sealed class OpenTelemetryListenerOption
{
    public bool UseSqlTag { get; set; } = true;

    public bool UseParameterTag { get; set; } = true;

    public bool UseResultTag { get; set; } = true;

    public bool UseExceptionTag { get; set; } = true;
}

public sealed class OpenTelemetryListener : IProfileListener, IDisposable
{
    private readonly OpenTelemetryListenerOption option;

    private readonly ActivitySource activitySource;

    public OpenTelemetryListener(OpenTelemetryListenerOption option)
    {
        this.option = option;
        activitySource = new ActivitySource(Source.Name, Source.Version);
    }

    public void Dispose()
    {
        activitySource.Dispose();
    }

    public object? NonQueryExecuting(in ProfilerExecutingContext context) =>
        StartActivity(context.EventType, context.Command);

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
        if (!option.UseResultTag)
        {
            return;
        }

        (state as Activity)?.SetTag("db.response.rows_affected", context.Result);
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context) =>
        StartActivity(context.EventType, context.Command);

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
        if (!option.UseResultTag)
        {
            return;
        }

        (state as Activity)?.SetTag("db.response.returned_value", context.Result);
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context) =>
        StartActivity(context.EventType, context.Command);

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
        if (!option.UseResultTag || (context.Result.RecordsAffected < 0))
        {
            return;
        }

        (state as Activity)?.SetTag("db.response.rows_affected", context.Result.RecordsAffected);
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
        if (state is not Activity activity)
        {
            return;
        }

        if (option.UseExceptionTag)
        {
            activity.SetTag("exception.message", context.Exception);
        }

        activity.SetTag("db.response.elapsed_ms", (long)context.Duration.TotalMilliseconds);
        activity.SetStatus(ActivityStatusCode.Error);
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
        if ((state is not Activity activity) || context.HasReader)
        {
            return;
        }

        if (activity.Status != ActivityStatusCode.Error)
        {
            activity.SetStatus(ActivityStatusCode.Ok);
        }

        activity.Dispose();
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context) =>
        StartBatchActivity(context.EventType, context.Batch);

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state)
    {
        if (!option.UseResultTag)
        {
            return;
        }

        (state as Activity)?.SetTag("db.response.rows_affected", context.Result);
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context) =>
        StartBatchActivity(context.EventType, context.Batch);

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state)
    {
        if (!option.UseResultTag || (context.Result.RecordsAffected < 0))
        {
            return;
        }

        (state as Activity)?.SetTag("db.response.rows_affected", context.Result.RecordsAffected);
    }

    public void BatchFailed(in BatchProfilerFailedContext context, object? state)
    {
        if (state is not Activity activity)
        {
            return;
        }

        if (option.UseExceptionTag)
        {
            activity.SetTag("exception.message", context.Exception);
        }

        activity.SetTag("db.response.elapsed_ms", (long)context.Duration.TotalMilliseconds);
        activity.SetStatus(ActivityStatusCode.Error);
    }

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
        if ((state is not Activity activity) || context.HasReader)
        {
            return;
        }

        if (activity.Status != ActivityStatusCode.Error)
        {
            activity.SetStatus(ActivityStatusCode.Ok);
        }

        activity.Dispose();
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state) =>
        RecordReaderFinished(state, context.RecordsRead, context.Duration);

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state) =>
        RecordReaderFinished(state, context.RecordsRead, context.Duration);

    private void RecordReaderFinished(object? state, int recordsRead, TimeSpan duration)
    {
        if (state is not Activity activity)
        {
            return;
        }

        if (option.UseResultTag)
        {
            activity.SetTag("db.response.rows_read", recordsRead);
        }

        activity.SetTag("db.response.elapsed_ms", (long)duration.TotalMilliseconds);
        activity.SetStatus(ActivityStatusCode.Ok);
        activity.Dispose();
    }

    private Activity? StartBatchActivity(EventType eventType, DbBatch batch)
    {
        var activity = activitySource.CreateActivity(eventType.AsString(), ActivityKind.Client);
        if (activity is null)
        {
            return null;
        }

        if (option.UseSqlTag)
        {
            activity.SetTag("db.query.text", MakeBatchSqlText(batch));
        }

        activity.Start();
        return activity;
    }

    [SkipLocalsInit]
    private static string MakeBatchSqlText(DbBatch batch)
    {
        var handler = new DefaultInterpolatedStringHandler(0, 0, default, stackalloc char[512]);

        var first = true;
        foreach (var cmd in batch.BatchCommands)
        {
            if (first)
            {
                first = false;
            }
            else
            {
                handler.AppendLiteral(" | ");
            }

            handler.AppendLiteral(cmd.CommandText);
        }

        return handler.ToStringAndClear();
    }

    private Activity? StartActivity(EventType eventType, DbCommand command)
    {
        var activity = activitySource.CreateActivity(eventType.AsString(), ActivityKind.Client);
        if (activity is null)
        {
            return null;
        }

        if (option.UseSqlTag)
        {
            activity.SetTag("db.query.text", command.CommandText);
        }

        if (option.UseParameterTag)
        {
            activity.SetTag("db.query.parameter", MakeParameterText(command));
        }

        activity.Start();
        return activity;
    }

    [SkipLocalsInit]
    private static string MakeParameterText(DbCommand command)
    {
        var handler = new DefaultInterpolatedStringHandler(0, 0, default, stackalloc char[256]);

        var first = true;
        foreach (DbParameter parameter in command.Parameters)
        {
            if (first)
            {
                first = false;
            }
            else
            {
                handler.AppendLiteral(", ");
            }

            handler.AppendLiteral(parameter.ParameterName);
            handler.AppendLiteral("=");
            switch (parameter.Value)
            {
                case null:
                    handler.AppendLiteral("NULL");
                    break;
                case ISpanFormattable sf:
                    handler.AppendFormatted(sf);
                    break;
                case IFormattable f:
                    handler.AppendLiteral(f.ToString(null, CultureInfo.InvariantCulture));
                    break;
                default:
                    handler.AppendLiteral(parameter.Value.ToString() ?? string.Empty);
                    break;
            }
        }

        return handler.ToStringAndClear();
    }
}
