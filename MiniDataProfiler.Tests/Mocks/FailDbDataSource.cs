namespace MiniDataProfiler.Mocks;

using System.Data.Common;

using Microsoft.Data.Sqlite;

internal sealed class FailDbDataSource(DbBatch? batch = null) : DbDataSource
{
    public override string ConnectionString => string.Empty;

    protected override DbConnection CreateDbConnection() => throw new NotSupportedException();

    protected override DbCommand CreateDbCommand(string? commandText = null) => new SqliteCommand();

    protected override DbBatch CreateDbBatch() => batch ?? new FakeDbBatch(fail: true);
}
