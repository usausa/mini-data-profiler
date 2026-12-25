namespace MiniDataProfiler.Mocks;

using Microsoft.Data.Sqlite;

internal sealed class PendingCommand : SqliteCommand
{
    private readonly Task pending;

    public PendingCommand(Task pending)
    {
        this.pending = pending;
    }

    public override async Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        await pending.ConfigureAwait(false);
        return 1;
    }
}
