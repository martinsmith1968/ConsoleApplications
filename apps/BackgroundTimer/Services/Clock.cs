namespace BackgroundTimer.Services;

/// <summary>The time, as the app sees it - a test replaces <see cref="Now"/> so that timers can be given an exact length.</summary>
internal static class Clock
{
    public static Func<DateTimeOffset> Now { get; set; } = () => DateTimeOffset.Now;
}
