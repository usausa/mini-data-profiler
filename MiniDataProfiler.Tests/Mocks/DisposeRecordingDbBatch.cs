namespace MiniDataProfiler.Mocks;

using System.Data;
using System.Data.Common;

internal sealed class DisposeRecordingDbBatch : DbBatch
{
    private readonly List<string> calls;

    private readonly FakeDbBatchCommandCollection commands = [];

    private int depth;

    protected override DbBatchCommandCollection DbBatchCommands => commands;

    public override int Timeout { get; set; }

    protected override DbConnection? DbConnection { get; set; }

    protected override DbTransaction? DbTransaction { get; set; }

    public DisposeRecordingDbBatch(List<string> calls)
    {
        this.calls = calls;
    }

    private void Record(string name)
    {
        if (depth == 0)
        {
            calls.Add(name);
        }
    }

    public override void Dispose()
    {
        Record("Batch.Dispose");
        depth++;
        base.Dispose();
        depth--;
    }

    public override async ValueTask DisposeAsync()
    {
        Record("Batch.DisposeAsync");
        depth++;
        await base.DisposeAsync().ConfigureAwait(false);
        depth--;
    }

    public override int ExecuteNonQuery() => 1;

    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => new DisposeRecordingDbDataReader(calls);

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken) =>
        Task.FromResult<DbDataReader>(new DisposeRecordingDbDataReader(calls));

    public override void Cancel() => Record("Batch.Cancel");

    public override void Prepare() => Record("Batch.Prepare");

    public override Task PrepareAsync(CancellationToken cancellationToken = default)
    {
        Record("Batch.PrepareAsync");
        return Task.CompletedTask;
    }

    public override object ExecuteScalar() => 1L;

    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken = default) => Task.FromResult<object?>(1L);

    protected override DbBatchCommand CreateDbBatchCommand() => new FakeDbBatchCommand();
}
