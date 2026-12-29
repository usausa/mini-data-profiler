namespace MiniDataProfiler.Mocks;

using System.Data;
using System.Data.Common;
using System.Transactions;

public class ProviderDbConnection : DbConnection
{
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string ConnectionString { get; set; } = string.Empty;

    public override int ConnectionTimeout => 7;

    public override string Database => DatabaseName;

    public string DatabaseName { get; set; } = string.Empty;

    public override string DataSource => "server";

    public override string ServerVersion => "1.2.3";

    public override ConnectionState State => ConnectionState.Open;

    public Transaction? EnlistedTransaction { get; private set; }

    public override bool CanCreateBatch => true;

    public override void Open()
    {
    }

    public override void Close()
    {
    }

    public override void ChangeDatabase(string databaseName) => DatabaseName = databaseName;

    public override void EnlistTransaction(Transaction? transaction) => EnlistedTransaction = transaction;

    protected override DbTransaction BeginDbTransaction(System.Data.IsolationLevel isolationLevel) => throw new NotSupportedException();

    protected override DbCommand CreateDbCommand() => new DisposeRecordingDbCommand([]);

    protected override DbBatch CreateDbBatch() => new FakeDbBatch();
}
