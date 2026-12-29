namespace MiniDataProfiler.Mocks;

using System.Data.Common;

internal sealed class DisposeRecordingDbDataSource : DbDataSource
{
    private readonly List<string> calls;

    private readonly DbConnection? commandConnection;

    public override string ConnectionString => string.Empty;

    public DbCommand? LastCommand { get; private set; }

    public DbBatch? LastBatch { get; private set; }

    public DisposeRecordingDbDataSource(List<string> calls, DbConnection? commandConnection = null)
    {
        this.calls = calls;
        this.commandConnection = commandConnection;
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

    protected override DbCommand CreateDbCommand(string? commandText = null) =>
        LastCommand = new DisposeRecordingDbCommand(calls) { Connection = commandConnection };

    protected override DbBatch CreateDbBatch() =>
        LastBatch = new DisposeRecordingDbBatch(calls) { Connection = commandConnection };
}
