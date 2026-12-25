namespace MiniDataProfiler.Mocks;

using Microsoft.Data.Sqlite;

internal sealed class PendingConnection : SqliteConnection
{
    private readonly Task pending;

    public PendingConnection(Task pending)
    {
        this.pending = pending;
    }

    public override SqliteCommand CreateCommand() => new PendingCommand(pending);
}
