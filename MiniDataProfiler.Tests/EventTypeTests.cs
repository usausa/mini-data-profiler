namespace MiniDataProfiler;

public sealed class EventTypeTests
{
    [Fact]
    public void AsStringReturnsNameExceptNone()
    {
        // Act & Assert
        Assert.Equal(string.Empty, EventType.None.AsString());
        Assert.All(Enum.GetValues<EventType>().Where(static x => x != EventType.None), static x => Assert.Equal(x.ToString(), x.AsString()));
    }
}
