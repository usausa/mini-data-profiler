namespace MiniDataProfiler;

using System.Data;
using System.Data.Common;
using System.Diagnostics;

internal sealed class ProfileDbBatch : DbBatch
{
    private readonly IProfileListener listener;

    private readonly DbBatch batch;

    private readonly bool wrapReader;

    private DbConnection? con;

    // ReSharper disable once ReplaceWithFieldKeyword
    private DbTransaction? tx;

    protected override DbBatchCommandCollection DbBatchCommands => batch.BatchCommands;

    public override int Timeout
    {
        get => batch.Timeout;
        set => batch.Timeout = value;
    }

    protected override DbConnection? DbConnection
    {
        get => con;
        set
        {
            con = value;
            batch.Connection = value is ProfileDbConnection wrapped ? wrapped.InnerConnection : value;
        }
    }

    protected override DbTransaction? DbTransaction
    {
        get => tx;
        set
        {
            tx = value;
            batch.Transaction = value is ProfileDbTransaction wrapped ? wrapped.InnerTransaction : value;
        }
    }

    public ProfileDbBatch(IProfileListener listener, ProfileDbConnection con, DbBatch batch, bool wrapReader)
    {
        this.listener = listener;
        this.con = con;
        this.batch = batch;
        this.wrapReader = wrapReader;

        batch.Connection = con.InnerConnection;
    }

    public override void Dispose()
    {
        batch.Dispose();
        base.Dispose();
    }

#pragma warning disable CA2215
    public override ValueTask DisposeAsync() => batch.DisposeAsync();
#pragma warning restore CA2215

    // Execute

    public override int ExecuteNonQuery()
    {
        var executingContext = new BatchProfilerExecutingContext(EventType.BatchExecuteNonQuery, this);
        var state = listener.BatchNonQueryExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        try
        {
            var result = batch.ExecuteNonQuery();
            var executedContext = new BatchProfilerExecutedContext<int>(EventType.BatchExecuteNonQuery, this, result, Stopwatch.GetElapsedTime(start));
            listener.BatchNonQueryExecuted(in executedContext, state);
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new BatchProfilerFailedContext(EventType.BatchExecuteNonQuery, this, ex, Stopwatch.GetElapsedTime(start));
            listener.BatchFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new BatchProfilerFinallyContext(EventType.BatchExecuteNonQuery, this);
            listener.BatchFinally(in finallyContext, state);
        }
    }

    public override async Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken = default)
    {
        var executingContext = new BatchProfilerExecutingContext(EventType.BatchExecuteNonQueryAsync, this);
        var state = listener.BatchNonQueryExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        try
        {
            var result = await batch.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            var executedContext = new BatchProfilerExecutedContext<int>(EventType.BatchExecuteNonQueryAsync, this, result, Stopwatch.GetElapsedTime(start));
            listener.BatchNonQueryExecuted(in executedContext, state);
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new BatchProfilerFailedContext(EventType.BatchExecuteNonQueryAsync, this, ex, Stopwatch.GetElapsedTime(start));
            listener.BatchFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new BatchProfilerFinallyContext(EventType.BatchExecuteNonQueryAsync, this);
            listener.BatchFinally(in finallyContext, state);
        }
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        var executingContext = new BatchProfilerExecutingContext(EventType.BatchExecuteReader, this);
        var state = listener.BatchReaderExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        var hasReader = false;
        try
        {
            var reader = batch.ExecuteReader(behavior);
            var executedContext = new BatchProfilerExecutedContext<DbDataReader>(EventType.BatchExecuteReader, this, reader, Stopwatch.GetElapsedTime(start));
            listener.BatchReaderExecuted(in executedContext, state);
            var result = Wrap(reader, EventType.BatchExecuteReader, start, state);
            hasReader = wrapReader;
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new BatchProfilerFailedContext(EventType.BatchExecuteReader, this, ex, Stopwatch.GetElapsedTime(start));
            listener.BatchFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new BatchProfilerFinallyContext(EventType.BatchExecuteReader, this, hasReader);
            listener.BatchFinally(in finallyContext, state);
        }
    }

    protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        var executingContext = new BatchProfilerExecutingContext(EventType.BatchExecuteReaderAsync, this);
        var state = listener.BatchReaderExecuting(in executingContext);
        var start = Stopwatch.GetTimestamp();
        var hasReader = false;
        try
        {
            var reader = await batch.ExecuteReaderAsync(behavior, cancellationToken).ConfigureAwait(false);
            var executedContext = new BatchProfilerExecutedContext<DbDataReader>(EventType.BatchExecuteReaderAsync, this, reader, Stopwatch.GetElapsedTime(start));
            listener.BatchReaderExecuted(in executedContext, state);
            var result = Wrap(reader, EventType.BatchExecuteReaderAsync, start, state);
            hasReader = wrapReader;
            return result;
        }
        catch (Exception ex)
        {
            var failedContext = new BatchProfilerFailedContext(EventType.BatchExecuteReaderAsync, this, ex, Stopwatch.GetElapsedTime(start));
            listener.BatchFailed(in failedContext, state);
            throw;
        }
        finally
        {
            var finallyContext = new BatchProfilerFinallyContext(EventType.BatchExecuteReaderAsync, this, hasReader);
            listener.BatchFinally(in finallyContext, state);
        }
    }

    private DbDataReader Wrap(DbDataReader reader, EventType eventType, long start, object? state) =>
        wrapReader ? new ProfileBatchDbDataReader(listener, this, reader, eventType, start, state) : reader;

    // Operation

    public override void Cancel() => batch.Cancel();

    public override void Prepare() => batch.Prepare();

    public override Task PrepareAsync(CancellationToken cancellationToken = default) => batch.PrepareAsync(cancellationToken);

    public override object? ExecuteScalar() => batch.ExecuteScalar();

    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken = default) => batch.ExecuteScalarAsync(cancellationToken);

    protected override DbBatchCommand CreateDbBatchCommand() => batch.CreateBatchCommand();
}
