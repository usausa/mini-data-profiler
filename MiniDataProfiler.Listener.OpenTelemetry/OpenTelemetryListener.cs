namespace MiniDataProfiler.Listener.OpenTelemetry;

using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

public sealed class OpenTelemetryListenerOption
{
    public bool UseSqlTag { get; set; } = true;

    public bool UseParameterTag { get; set; } = true;

    public bool UseResultTag { get; set; } = true;

    public bool UseScalarValueTag { get; set; } = true;

    public bool UseExceptionTag { get; set; } = true;

    public Func<DbParameter, object?>? ParameterValueSelector { get; set; }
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

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state) =>
        RecordAffectedRows(state, context.Result);

    public object? ScalarExecuting(in ProfilerExecutingContext context) =>
        StartActivity(context.EventType, context.Command);

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state) =>
        RecordScalarValue(state, context.Result);

    public object? ReaderExecuting(in ProfilerExecutingContext context) =>
        StartActivity(context.EventType, context.Command);

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state) =>
        RecordAffectedRows(state, context.Result.RecordsAffected);

    public void CommandFailed(in ProfilerFailedContext context, object? state) =>
        RecordFailed(state, context.Exception);

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
        if (!context.HasReader)
        {
            (state as Activity)?.Dispose();
        }
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state) =>
        RecordReaderFinished(state, context.RecordsRead);

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context) =>
        StartBatchActivity(context.EventType, context.Batch);

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state) =>
        RecordAffectedRows(state, context.Result);

    public object? BatchScalarExecuting(in BatchProfilerExecutingContext context) =>
        StartBatchActivity(context.EventType, context.Batch);

    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state) =>
        RecordScalarValue(state, context.Result);

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context) =>
        StartBatchActivity(context.EventType, context.Batch);

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state) =>
        RecordAffectedRows(state, context.Result.RecordsAffected);

    public void BatchFailed(in BatchProfilerFailedContext context, object? state) =>
        RecordFailed(state, context.Exception);

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
        if (!context.HasReader)
        {
            (state as Activity)?.Dispose();
        }
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state) =>
        RecordReaderFinished(state, context.RecordsRead);

    private void RecordAffectedRows(object? state, int rows)
    {
        if (option.UseResultTag && (rows >= 0) && (state is Activity { IsAllDataRequested: true } activity))
        {
            activity.SetTag("db.response.affected_rows", rows);
        }
    }

    private void RecordScalarValue(object? state, object? value)
    {
        if (option.UseScalarValueTag && (state is Activity { IsAllDataRequested: true } activity))
        {
            activity.SetTag("db.response.scalar_value", value);
        }
    }

    private void RecordFailed(object? state, Exception exception)
    {
        if (state is not Activity activity)
        {
            return;
        }

        if (activity.IsAllDataRequested)
        {
            var code = (exception as DbException)?.SqlState;
            if (String.IsNullOrEmpty(code))
            {
                activity.SetTag("error.type", exception.GetType().FullName);
            }
            else
            {
                activity.SetTag("db.response.status_code", code);
                activity.SetTag("error.type", code);
            }
        }

        activity.SetStatus(ActivityStatusCode.Error, option.UseExceptionTag ? exception.Message : null);
    }

    private void RecordReaderFinished(object? state, int recordsRead)
    {
        if (state is not Activity activity)
        {
            return;
        }

        if (option.UseResultTag && activity.IsAllDataRequested)
        {
            activity.SetTag("db.response.returned_rows", recordsRead);
        }

        activity.Dispose();
    }

    private Activity? StartActivity(EventType eventType, DbCommand command)
    {
        if (!activitySource.HasListeners())
        {
            return null;
        }

        var procedure = command.CommandType == CommandType.StoredProcedure ? command.CommandText : null;
        var activity = CreateActivity(eventType, command.Connection, (command as ProfileDbCommand)?.InnerCommand ?? command, procedure is null ? null : "EXECUTE", procedure);
        if (activity is null)
        {
            return null;
        }

        if (activity.IsAllDataRequested)
        {
            if (option.UseSqlTag)
            {
                activity.AddTag("db.query.text", command.CommandText);
            }

            if (option.UseParameterTag)
            {
                SetParameterTags(activity, command.Parameters);
            }
        }

        activity.Start();
        return activity;
    }

    private Activity? StartBatchActivity(EventType eventType, DbBatch batch)
    {
        if (!activitySource.HasListeners())
        {
            return null;
        }

        var commands = batch.BatchCommands;
        var count = commands.Count;
        var procedure = (count == 1) && (commands[0].CommandType == CommandType.StoredProcedure) ? commands[0].CommandText : null;
        var operation = count == 1 ? (procedure is null ? null : "EXECUTE") : "BATCH";
        var activity = CreateActivity(eventType, batch.Connection, (batch as ProfileDbBatch)?.InnerBatch ?? batch, operation, procedure);
        if (activity is null)
        {
            return null;
        }

        if (activity.IsAllDataRequested)
        {
            if (count != 1)
            {
                activity.AddTag("db.operation.batch.size", count);
            }

            if (option.UseSqlTag)
            {
                activity.AddTag("db.query.text", HasSameText(commands) ? commands[0].CommandText : MakeBatchSqlText(commands));
            }
        }

        activity.Start();
        return activity;
    }

    private Activity? CreateActivity(EventType eventType, DbConnection? connection, object provider, string? operation, string? procedure)
    {
        var con = connection is ProfileDbConnection profile ? profile.InnerConnection : connection;
        var system = DbSystem.GetName(con ?? provider);
        var database = con?.Database;
        var target = procedure ?? database;

        string name;
        if (String.IsNullOrEmpty(target))
        {
            name = operation ?? system;
        }
        else
        {
            name = operation is null ? target : $"{operation} {target}";
        }

        var activity = activitySource.CreateActivity(name, ActivityKind.Client);
        if (activity is not { IsAllDataRequested: true })
        {
            return activity;
        }

        activity.AddTag("db.system.name", system);
        if (!String.IsNullOrEmpty(database))
        {
            activity.AddTag("db.namespace", database);
        }

        if (operation is not null)
        {
            activity.AddTag("db.operation.name", operation);
        }

        if (procedure is not null)
        {
            activity.AddTag("db.stored_procedure.name", procedure);
        }

        activity.AddTag("db.client.method", eventType.AsString());
        return activity;
    }

    private static bool HasSameText(DbBatchCommandCollection commands)
    {
        for (var i = 1; i < commands.Count; i++)
        {
            if (commands[i].CommandText != commands[0].CommandText)
            {
                return false;
            }
        }

        return commands.Count > 0;
    }

    [SkipLocalsInit]
    private static string MakeBatchSqlText(DbBatchCommandCollection commands)
    {
        var handler = new DefaultInterpolatedStringHandler(0, 0, default, stackalloc char[512]);

        for (var i = 0; i < commands.Count; i++)
        {
            if (i > 0)
            {
                handler.AppendLiteral("; ");
            }

            handler.AppendLiteral(commands[i].CommandText);
        }

        return handler.ToStringAndClear();
    }

    private void SetParameterTags(Activity activity, DbParameterCollection parameters)
    {
        for (var i = 0; i < parameters.Count; i++)
        {
            var parameter = parameters[i];
            var key = String.IsNullOrEmpty(parameter.ParameterName) ? i.ToString(CultureInfo.InvariantCulture) : parameter.ParameterName;
            var value = option.ParameterValueSelector is null ? parameter.Value : option.ParameterValueSelector(parameter);
            activity.AddTag("db.query.parameter." + key, FormatValue(value));
        }
    }

    private static string FormatValue(object? value) =>
        value switch
        {
            null or DBNull => "NULL",
            string s => s,
            byte[] bytes => String.Create(CultureInfo.InvariantCulture, $"byte[{bytes.Length}]"),
            DateTime or DateTimeOffset or DateOnly or TimeOnly => ((IFormattable)value).ToString("O", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
}
