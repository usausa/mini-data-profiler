namespace MiniDataProfiler;

using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

// ReSharper disable ReplaceWithFieldKeyword
public sealed class ProfileDbCommand : DbCommand
{
    private readonly IProfileListener listener;

    private readonly bool wrapReader;

    private DbConnection? con;

    private DbTransaction? tx;

    public DbCommand InnerCommand { get; }

    [AllowNull]
#pragma warning disable CA2100
    public override string CommandText
    {
        get => InnerCommand.CommandText;
        set => InnerCommand.CommandText = value;
    }
#pragma warning restore CA2100

    public override int CommandTimeout
    {
        get => InnerCommand.CommandTimeout;
        set => InnerCommand.CommandTimeout = value;
    }

    public override CommandType CommandType
    {
        get => InnerCommand.CommandType;
        set => InnerCommand.CommandType = value;
    }

    protected override DbConnection? DbConnection
    {
        get => con;
        set
        {
            con = value;
            InnerCommand.Connection = value is ProfileDbConnection wrapped ? wrapped.InnerConnection : value;
        }
    }

    protected override DbParameterCollection DbParameterCollection => InnerCommand.Parameters;

    public override bool DesignTimeVisible
    {
        get => InnerCommand.DesignTimeVisible;
        set => InnerCommand.DesignTimeVisible = value;
    }

    public override UpdateRowSource UpdatedRowSource
    {
        get => InnerCommand.UpdatedRowSource;
        set => InnerCommand.UpdatedRowSource = value;
    }

    // ReSharper disable once ConvertToAutoProperty
    protected override DbTransaction? DbTransaction
    {
        get => tx;
        set
        {
            tx = value;
            InnerCommand.Transaction = value is ProfileDbTransaction wrapped ? wrapped.InnerTransaction : value;
        }
    }

    internal ProfileDbCommand(IProfileListener listener, ProfileDbConnection? con, DbCommand cmd, bool wrapReader)
    {
        this.listener = listener;
        this.con = con;
        InnerCommand = cmd;
        this.wrapReader = wrapReader;

        if (con is not null)
        {
            cmd.Connection = con.InnerConnection;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            InnerCommand.Dispose();
        }

        base.Dispose(disposing);
    }

#pragma warning disable CA2215
    public override async ValueTask DisposeAsync()
    {
        await InnerCommand.DisposeAsync().ConfigureAwait(false);
        base.Dispose(true);
        GC.SuppressFinalize(this);
    }
#pragma warning restore CA2215

    // Execute

    public override int ExecuteNonQuery()
    {
        var executingContext = new ProfilerExecutingContext(EventType.ExecuteNonQuery, this);
        var state = listener.NonQueryExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        try
        {
            var result = InnerCommand.ExecuteNonQuery();
            var executedContext = new ProfilerExecutedContext<int>(EventType.ExecuteNonQuery, this, result, Stopwatch.GetElapsedTime(start));
            listener.NonQueryExecuted(in executedContext, state);
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new ProfilerFailedContext(EventType.ExecuteNonQuery, this, ex, Stopwatch.GetElapsedTime(start));
            listener.CommandFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new ProfilerFinallyContext(EventType.ExecuteNonQuery, this);
            listener.CommandFinally(in finallyContext, state);
        }
    }

    public override async Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        var executingContext = new ProfilerExecutingContext(EventType.ExecuteNonQueryAsync, this);
        var state = listener.NonQueryExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        try
        {
            var result = await InnerCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            var executedContext = new ProfilerExecutedContext<int>(EventType.ExecuteNonQueryAsync, this, result, Stopwatch.GetElapsedTime(start));
            listener.NonQueryExecuted(in executedContext, state);

            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new ProfilerFailedContext(EventType.ExecuteNonQueryAsync, this, ex, Stopwatch.GetElapsedTime(start));
            listener.CommandFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new ProfilerFinallyContext(EventType.ExecuteNonQueryAsync, this);
            listener.CommandFinally(in finallyContext, state);
        }
    }

    public override object? ExecuteScalar()
    {
        var executingContext = new ProfilerExecutingContext(EventType.ExecuteScalar, this);
        var state = listener.ScalarExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        try
        {
            var result = InnerCommand.ExecuteScalar();

            var executedContext = new ProfilerExecutedContext<object?>(EventType.ExecuteScalar, this, result, Stopwatch.GetElapsedTime(start));
            listener.ScalarExecuted(in executedContext, state);

            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new ProfilerFailedContext(EventType.ExecuteScalar, this, ex, Stopwatch.GetElapsedTime(start));
            listener.CommandFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new ProfilerFinallyContext(EventType.ExecuteScalar, this);
            listener.CommandFinally(in finallyContext, state);
        }
    }

    public override async Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        var executingContext = new ProfilerExecutingContext(EventType.ExecuteScalarAsync, this);
        var state = listener.ScalarExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        try
        {
            var result = await InnerCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

            var executedContext = new ProfilerExecutedContext<object?>(EventType.ExecuteScalarAsync, this, result, Stopwatch.GetElapsedTime(start));
            listener.ScalarExecuted(in executedContext, state);

            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new ProfilerFailedContext(EventType.ExecuteScalarAsync, this, ex, Stopwatch.GetElapsedTime(start));
            listener.CommandFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new ProfilerFinallyContext(EventType.ExecuteScalarAsync, this);
            listener.CommandFinally(in finallyContext, state);
        }
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        var executingContext = new ProfilerExecutingContext(EventType.ExecuteReader, this);
        var state = listener.ReaderExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        var hasReader = false;
        try
        {
            var reader = InnerCommand.ExecuteReader(behavior);

            var executedContext = new ProfilerExecutedContext<DbDataReader>(EventType.ExecuteReader, this, reader, Stopwatch.GetElapsedTime(start));
            listener.ReaderExecuted(in executedContext, state);

            var result = Wrap(reader, EventType.ExecuteReader, start, state);
            hasReader = wrapReader;
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new ProfilerFailedContext(EventType.ExecuteReader, this, ex, Stopwatch.GetElapsedTime(start));
            listener.CommandFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new ProfilerFinallyContext(EventType.ExecuteReader, this, hasReader);
            listener.CommandFinally(in finallyContext, state);
        }
    }

    protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        var executingContext = new ProfilerExecutingContext(EventType.ExecuteReaderAsync, this);
        var state = listener.ReaderExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        var hasReader = false;
        try
        {
            var reader = await InnerCommand.ExecuteReaderAsync(behavior, cancellationToken).ConfigureAwait(false);

            var executedContext = new ProfilerExecutedContext<DbDataReader>(EventType.ExecuteReaderAsync, this, reader, Stopwatch.GetElapsedTime(start));
            listener.ReaderExecuted(in executedContext, state);

            var result = Wrap(reader, EventType.ExecuteReaderAsync, start, state);
            hasReader = wrapReader;
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new ProfilerFailedContext(EventType.ExecuteReaderAsync, this, ex, Stopwatch.GetElapsedTime(start));
            listener.CommandFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new ProfilerFinallyContext(EventType.ExecuteReaderAsync, this, hasReader);
            listener.CommandFinally(in finallyContext, state);
        }
    }

    private DbDataReader Wrap(DbDataReader reader, EventType eventType, long start, object? state) =>
        wrapReader ? new ProfileCommandDbDataReader(listener, this, reader, eventType, start, state) : reader;

    // Operation

    public override void Cancel() => InnerCommand.Cancel();

    public override void Prepare() => InnerCommand.Prepare();

    public override Task PrepareAsync(CancellationToken cancellationToken = default) => InnerCommand.PrepareAsync(cancellationToken);

    protected override DbParameter CreateDbParameter() => InnerCommand.CreateParameter();
}
