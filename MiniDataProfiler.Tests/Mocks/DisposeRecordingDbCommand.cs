namespace MiniDataProfiler.Mocks;

using System.Data;
using System.Data.Common;

internal sealed class DisposeRecordingDbCommand : DbCommand
{
    private readonly List<string> calls;

    private int depth;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string CommandText { get; set; } = string.Empty;

    public override int CommandTimeout { get; set; }

    public override CommandType CommandType { get; set; }

    protected override DbConnection? DbConnection { get; set; }

    protected override DbParameterCollection DbParameterCollection { get; } = new FakeDbParameterCollection();

    public override bool DesignTimeVisible { get; set; }

    public override UpdateRowSource UpdatedRowSource { get; set; }

    protected override DbTransaction? DbTransaction { get; set; }

    public DisposeRecordingDbCommand(List<string> calls)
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
        Record("Command.Dispose");
        depth++;
        base.Dispose(disposing);
        depth--;
    }

    public override async ValueTask DisposeAsync()
    {
        Record("Command.DisposeAsync");
        depth++;
        await base.DisposeAsync().ConfigureAwait(false);
        depth--;
    }

    public override int ExecuteNonQuery() => 1;

    public override object? ExecuteScalar() => null;

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => new DisposeRecordingDbDataReader(calls);

    public override void Cancel() => Record("Command.Cancel");

    public override void Prepare() => Record("Command.Prepare");

    public override Task PrepareAsync(CancellationToken cancellationToken = default)
    {
        Record("Command.PrepareAsync");
        return Task.CompletedTask;
    }

    protected override DbParameter CreateDbParameter() => throw new NotSupportedException();
}
