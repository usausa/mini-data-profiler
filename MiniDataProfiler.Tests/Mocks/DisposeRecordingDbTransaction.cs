namespace MiniDataProfiler.Mocks;

using System.Data;
using System.Data.Common;

internal sealed class DisposeRecordingDbTransaction : DbTransaction
{
    private readonly List<string> calls;

    private int depth;

    protected override DbConnection? DbConnection => null;

    public override IsolationLevel IsolationLevel { get; }

    public DisposeRecordingDbTransaction(List<string> calls, IsolationLevel isolationLevel = IsolationLevel.Unspecified)
    {
        this.calls = calls;
        IsolationLevel = isolationLevel;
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
        Record("Transaction.Dispose");
        depth++;
        base.Dispose(disposing);
        depth--;
    }

    public override async ValueTask DisposeAsync()
    {
        Record("Transaction.DisposeAsync");
        depth++;
        await base.DisposeAsync().ConfigureAwait(false);
        depth--;
    }

    public override void Commit()
    {
    }

    public override void Rollback()
    {
    }
}
