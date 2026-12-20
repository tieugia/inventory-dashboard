namespace Inventory.SharedKernel;

public static class TimeProviderExtensions
{
    public static DateTimeOffset GetUtcNowMilliseconds(this TimeProvider clock)
    {
        var utcNow = clock.GetUtcNow();
        return new DateTimeOffset(utcNow.Ticks - utcNow.Ticks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
    }
}
