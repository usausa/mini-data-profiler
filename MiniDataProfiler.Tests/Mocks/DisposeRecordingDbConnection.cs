namespace MiniDataProfiler.Mocks;

using System.Data;
using System.Data.Common;

internal sealed class DisposeRecordingDbConnection : DbConnection
{
    private readonly List<string> calls;

    private int depth;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database => string.Empty;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => ConnectionState.Open;

    public override bool CanCreateBatch => true;

    public DbCommand? LastCommand { get; private set; }

    public DbBatch? LastBatch { get; private set; }

    public DisposeRecordingDbConnection(List<string> calls)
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

    protected override void Dispose(bool disposing)
    {
        Record("Connection.Dispose");
        depth++;
        base.Dispose(disposing);
        depth--;
    }

    public override async ValueTask DisposeAsync()
    {
        Record("Connection.DisposeAsync");
        depth++;
        await base.DisposeAsync().ConfigureAwait(false);
        depth--;
    }

    public override void Open()
    {
    }

    public override void Close()
    {
    }

    public override void ChangeDatabase(string databaseName)
    {
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        new DisposeRecordingDbTransaction(calls, isolationLevel);

    protected override DbCommand CreateDbCommand() => LastCommand = new DisposeRecordingDbCommand(calls);

    protected override DbBatch CreateDbBatch() => LastBatch = new DisposeRecordingDbBatch(calls);
}
