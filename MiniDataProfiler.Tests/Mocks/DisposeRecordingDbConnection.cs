namespace MiniDataProfiler.Mocks;

using System.Data;
using System.Data.Common;

internal sealed class DisposeRecordingDbConnection : DbConnection
{
    private readonly List<string> calls;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database => string.Empty;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => ConnectionState.Open;

    public override bool CanCreateBatch => true;

    public DisposeRecordingDbConnection(List<string> calls)
    {
        this.calls = calls;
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
        throw new NotSupportedException();

    protected override DbCommand CreateDbCommand() => throw new NotSupportedException();

    protected override DbBatch CreateDbBatch() => new DisposeRecordingDbBatch(calls);
}
