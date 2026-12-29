namespace MiniDataProfiler.Listener.Logging;

using System.Data.Common;
using System.Globalization;
using System.Runtime.CompilerServices;

using Microsoft.Extensions.Logging;

public sealed class LoggingListenerOption
{
    public bool OutputStartLog { get; set; }

    public bool OutputFinallyLog { get; set; } = true;

    public bool OutputExceptionLog { get; set; }

    public bool OutputParameter { get; set; } = true;

    public bool OutputResult { get; set; } = true;

    public Func<DbParameter, object?>? ParameterValueSelector { get; set; }

    public TimeSpan ElapsedThreshold { get; set; } = TimeSpan.Zero;
}

public sealed class LoggingListener : IProfileListener
{
    private readonly ILogger<LoggingListener> log;

    private readonly LoggingListenerOption option;

    public LoggingListener(ILogger<LoggingListener> log, LoggingListenerOption option)
    {
        this.log = log;
        this.option = option;
    }

    public object? NonQueryExecuting(in ProfilerExecutingContext context)
    {
        if (!option.OutputStartLog || !log.IsEnabled(LogLevel.Information))
        {
            return null;
        }

        if (option.OutputParameter)
        {
            log.InfoExecutingWithParameter(context.EventType.AsString(), context.Command.CommandText, MakeParameterText(context.Command));
        }
        else
        {
            log.InfoExecuting(context.EventType.AsString(), context.Command.CommandText);
        }

        return null;
    }

    public void NonQueryExecuted(in ProfilerExecutedContext<int> context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        if (option.OutputParameter)
        {
            log.InfoNonQueryExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, context.Command.CommandText, MakeParameterText(context.Command));
        }
        else
        {
            log.InfoNonQueryExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, context.Command.CommandText);
        }
    }

    public object? ScalarExecuting(in ProfilerExecutingContext context)
    {
        if (!option.OutputStartLog || !log.IsEnabled(LogLevel.Information))
        {
            return null;
        }

        if (option.OutputParameter)
        {
            log.InfoExecutingWithParameter(context.EventType.AsString(), context.Command.CommandText, MakeParameterText(context.Command));
        }
        else
        {
            log.InfoExecuting(context.EventType.AsString(), context.Command.CommandText);
        }

        return null;
    }

    public void ScalarExecuted(in ProfilerExecutedContext<object?> context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        if (option.OutputResult)
        {
            if (option.OutputParameter)
            {
                log.InfoScalarExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, context.Command.CommandText, MakeParameterText(context.Command));
            }
            else
            {
                log.InfoScalarExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, context.Command.CommandText);
            }
        }
        else
        {
            if (option.OutputParameter)
            {
                log.InfoScalarExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Command.CommandText, MakeParameterText(context.Command));
            }
            else
            {
                log.InfoScalarExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Command.CommandText);
            }
        }
    }

    public object? ReaderExecuting(in ProfilerExecutingContext context)
    {
        if (!option.OutputStartLog || !log.IsEnabled(LogLevel.Information))
        {
            return null;
        }

        if (option.OutputParameter)
        {
            log.InfoExecutingWithParameter(context.EventType.AsString(), context.Command.CommandText, MakeParameterText(context.Command));
        }
        else
        {
            log.InfoExecuting(context.EventType.AsString(), context.Command.CommandText);
        }

        return null;
    }

    public void ReaderExecuted(in ProfilerExecutedContext<DbDataReader> context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var records = context.Result.RecordsAffected;
        if (records < 0)
        {
            if (option.OutputParameter)
            {
                log.InfoReaderExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Command.CommandText, MakeParameterText(context.Command));
            }
            else
            {
                log.InfoReaderExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Command.CommandText);
            }
        }
        else
        {
            if (option.OutputParameter)
            {
                log.InfoReaderExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), records, context.Command.CommandText, MakeParameterText(context.Command));
            }
            else
            {
                log.InfoReaderExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), records, context.Command.CommandText);
            }
        }
    }

    public void CommandFailed(in ProfilerFailedContext context, object? state)
    {
        if (!option.OutputExceptionLog || !log.IsEnabled(LogLevel.Error))
        {
            return;
        }

        if (option.OutputParameter)
        {
            log.ErrorExceptionWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Command.CommandText, MakeParameterText(context.Command), context.Exception);
        }
        else
        {
            log.ErrorException((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Command.CommandText, context.Exception);
        }
    }

    public void CommandFinally(in ProfilerFinallyContext context, object? state)
    {
        // Do Nothing
    }

    public void ReaderFinished(in ProfilerReaderFinishedContext context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        if (option.OutputParameter)
        {
            log.InfoReaderFinishedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.RecordsRead, context.Command.CommandText, MakeParameterText(context.Command));
        }
        else
        {
            log.InfoReaderFinished((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.RecordsRead, context.Command.CommandText);
        }
    }

    public object? BatchNonQueryExecuting(in BatchProfilerExecutingContext context)
    {
        if (!option.OutputStartLog || !log.IsEnabled(LogLevel.Information))
        {
            return null;
        }

        if (option.OutputParameter)
        {
            log.InfoExecutingWithParameter(context.EventType.AsString(), MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
        }
        else
        {
            log.InfoExecuting(context.EventType.AsString(), MakeBatchSqlText(context.Batch));
        }

        return null;
    }

    public void BatchNonQueryExecuted(in BatchProfilerExecutedContext<int> context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        if (option.OutputParameter)
        {
            log.InfoNonQueryExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
        }
        else
        {
            log.InfoNonQueryExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, MakeBatchSqlText(context.Batch));
        }
    }

    public object? BatchScalarExecuting(in BatchProfilerExecutingContext context)
    {
        if (!option.OutputStartLog || !log.IsEnabled(LogLevel.Information))
        {
            return null;
        }

        if (option.OutputParameter)
        {
            log.InfoExecutingWithParameter(context.EventType.AsString(), MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
        }
        else
        {
            log.InfoExecuting(context.EventType.AsString(), MakeBatchSqlText(context.Batch));
        }

        return null;
    }

    public void BatchScalarExecuted(in BatchProfilerExecutedContext<object?> context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        if (option.OutputResult)
        {
            if (option.OutputParameter)
            {
                log.InfoScalarExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
            }
            else
            {
                log.InfoScalarExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.Result, MakeBatchSqlText(context.Batch));
            }
        }
        else
        {
            if (option.OutputParameter)
            {
                log.InfoScalarExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
            }
            else
            {
                log.InfoScalarExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), MakeBatchSqlText(context.Batch));
            }
        }
    }

    public object? BatchReaderExecuting(in BatchProfilerExecutingContext context)
    {
        if (!option.OutputStartLog || !log.IsEnabled(LogLevel.Information))
        {
            return null;
        }

        if (option.OutputParameter)
        {
            log.InfoExecutingWithParameter(context.EventType.AsString(), MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
        }
        else
        {
            log.InfoExecuting(context.EventType.AsString(), MakeBatchSqlText(context.Batch));
        }

        return null;
    }

    public void BatchReaderExecuted(in BatchProfilerExecutedContext<DbDataReader> context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var records = context.Result.RecordsAffected;
        if (records < 0)
        {
            if (option.OutputParameter)
            {
                log.InfoReaderExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
            }
            else
            {
                log.InfoReaderExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), MakeBatchSqlText(context.Batch));
            }
        }
        else
        {
            if (option.OutputParameter)
            {
                log.InfoReaderExecutedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), records, MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
            }
            else
            {
                log.InfoReaderExecuted((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), records, MakeBatchSqlText(context.Batch));
            }
        }
    }

    public void BatchFailed(in BatchProfilerFailedContext context, object? state)
    {
        if (!option.OutputExceptionLog || !log.IsEnabled(LogLevel.Error))
        {
            return;
        }

        if (option.OutputParameter)
        {
            log.ErrorExceptionWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch), context.Exception);
        }
        else
        {
            log.ErrorException((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), MakeBatchSqlText(context.Batch), context.Exception);
        }
    }

    public void BatchFinally(in BatchProfilerFinallyContext context, object? state)
    {
        // Do Nothing
    }

    public void BatchReaderFinished(in BatchProfilerReaderFinishedContext context, object? state)
    {
        if (!option.OutputFinallyLog || (context.Duration < option.ElapsedThreshold) || !log.IsEnabled(LogLevel.Information))
        {
            return;
        }

        if (option.OutputParameter)
        {
            log.InfoReaderFinishedWithParameter((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.RecordsRead, MakeBatchSqlText(context.Batch), MakeBatchParameterText(context.Batch));
        }
        else
        {
            log.InfoReaderFinished((long)context.Duration.TotalMilliseconds, context.EventType.AsString(), context.RecordsRead, MakeBatchSqlText(context.Batch));
        }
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

    [SkipLocalsInit]
    private string MakeParameterText(DbCommand command)
    {
        var handler = new DefaultInterpolatedStringHandler(0, 0, CultureInfo.InvariantCulture, stackalloc char[256]);

        AppendParameters(ref handler, command.Parameters);

        return handler.ToStringAndClear();
    }

    [SkipLocalsInit]
    private string MakeBatchParameterText(DbBatch batch)
    {
        var handler = new DefaultInterpolatedStringHandler(0, 0, CultureInfo.InvariantCulture, stackalloc char[256]);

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

            AppendParameters(ref handler, cmd.Parameters);
        }

        return handler.ToStringAndClear();
    }

    private void AppendParameters(ref DefaultInterpolatedStringHandler handler, DbParameterCollection parameters)
    {
        var first = true;
        foreach (DbParameter parameter in parameters)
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
            var value = option.ParameterValueSelector is null ? parameter.Value : option.ParameterValueSelector(parameter);
            switch (value)
            {
                case null:
                case DBNull:
                    handler.AppendLiteral("NULL");
                    break;
                case string s:
                    handler.AppendLiteral(s);
                    break;
                case byte[] bytes:
                    handler.AppendLiteral("byte[");
                    handler.AppendFormatted(bytes.Length);
                    handler.AppendLiteral("]");
                    break;
                case DateTime or DateTimeOffset or DateOnly or TimeOnly:
                    handler.AppendFormatted((ISpanFormattable)value, "O");
                    break;
                case ISpanFormattable sf:
                    handler.AppendFormatted(sf);
                    break;
                case IFormattable f:
                    handler.AppendLiteral(f.ToString(null, CultureInfo.InvariantCulture));
                    break;
                default:
                    handler.AppendLiteral(value.ToString() ?? string.Empty);
                    break;
            }
        }
    }
}

internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL execute. event=[{eventType}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoExecutingWithParameter(this ILogger logger, string eventType, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL execute. event=[{eventType}], sql=[{sql}]")]
    public static partial void InfoExecuting(this ILogger logger, string eventType, string sql);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], effect=[{effect}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoNonQueryExecutedWithParameter(this ILogger logger, long elapsed, string eventType, int effect, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], effect=[{effect}], sql=[{sql}]")]
    public static partial void InfoNonQueryExecuted(this ILogger logger, long elapsed, string eventType, int effect, string sql);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], result=[{result}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoScalarExecutedWithParameter(this ILogger logger, long elapsed, string eventType, object? result, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], result=[{result}], sql=[{sql}]")]
    public static partial void InfoScalarExecuted(this ILogger logger, long elapsed, string eventType, object? result, string sql);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoScalarExecutedWithParameter(this ILogger logger, long elapsed, string eventType, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], sql=[{sql}]")]
    public static partial void InfoScalarExecuted(this ILogger logger, long elapsed, string eventType, string sql);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], records=[{records}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoReaderExecutedWithParameter(this ILogger logger, long elapsed, string eventType, int records, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], records=[{records}], sql=[{sql}]")]
    public static partial void InfoReaderExecuted(this ILogger logger, long elapsed, string eventType, int records, string sql);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoReaderExecutedWithParameter(this ILogger logger, long elapsed, string eventType, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "SQL executed. elapsed=[{elapsed}], event=[{eventType}], sql=[{sql}]")]
    public static partial void InfoReaderExecuted(this ILogger logger, long elapsed, string eventType, string sql);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "Reader finished. elapsed=[{elapsed}], event=[{eventType}], records=[{records}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void InfoReaderFinishedWithParameter(this ILogger logger, long elapsed, string eventType, int records, string sql, string parameter);

    [LoggerMessage(Level = LogLevel.Information, SkipEnabledCheck = true, Message = "Reader finished. elapsed=[{elapsed}], event=[{eventType}], records=[{records}], sql=[{sql}]")]
    public static partial void InfoReaderFinished(this ILogger logger, long elapsed, string eventType, int records, string sql);

    [LoggerMessage(Level = LogLevel.Error, SkipEnabledCheck = true, Message = "SQL exception. elapsed=[{elapsed}], event=[{eventType}], sql=[{sql}], parameter=[{parameter}]")]
    public static partial void ErrorExceptionWithParameter(this ILogger logger, long elapsed, string eventType, string sql, string parameter, Exception ex);

    [LoggerMessage(Level = LogLevel.Error, SkipEnabledCheck = true, Message = "SQL exception. elapsed=[{elapsed}], event=[{eventType}], sql=[{sql}]")]
    public static partial void ErrorException(this ILogger logger, long elapsed, string eventType, string sql, Exception ex);
}
