namespace MiniDataProfiler.Mocks;

using System.Data.Common;

internal sealed class DisposeRecordingDbDataSource : DbDataSource
{
    private readonly List<string> calls;

    public override string ConnectionString => string.Empty;

    public DisposeRecordingDbDataSource(List<string> calls)
    {
        this.calls = calls;
    }

    protected override void Dispose(bool disposing)
    {
        calls.Add(disposing ? "DataSource.Dispose(true)" : "DataSource.Dispose(false)");
        base.Dispose(disposing);
    }

    protected override ValueTask DisposeAsyncCore()
    {
        calls.Add("DataSource.DisposeAsyncCore");
        return base.DisposeAsyncCore();
    }

    protected override DbConnection CreateDbConnection() => new DisposeRecordingDbConnection(calls);

    protected override DbCommand CreateDbCommand(string? commandText = null) => new DisposeRecordingDbCommand(calls);

    protected override DbBatch CreateDbBatch() => new DisposeRecordingDbBatch(calls);
}
