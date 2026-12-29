namespace MiniDataProfiler.Mocks;

using System.Data.Common;

public sealed class StateDbException : DbException
{
    public override string? SqlState { get; }

    public StateDbException()
    {
    }

    public StateDbException(string message)
        : base(message)
    {
    }

    public StateDbException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public StateDbException(string message, string sqlState)
        : base(message)
    {
        SqlState = sqlState;
    }
}
