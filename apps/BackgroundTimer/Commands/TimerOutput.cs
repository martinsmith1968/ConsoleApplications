using BackgroundTimer.Services;

namespace BackgroundTimer.Commands;

/// <summary>What the commands say.</summary>
internal static class TimerOutput
{
    public static void ShowDataFile(TimerStore store)
    {
        Console.Out.WriteLine($"Accessing Data File: {store.Path}");
        Console.Out.WriteLine();
    }

    public static void ShowTimer(TimerEntry timer)
    {
        Console.Out.WriteLine(Describe(timer));
        Console.Out.WriteLine();
    }

    /// <summary>The name, when it was started and its state, e.g. <c>build 2026-12-16 09:30:00 - Active</c>.</summary>
    public static string Describe(TimerEntry timer)
        => $"{timer.Name} {TimerFormatter.FormatTime(timer.Started.ToLocalTime(), TimerFormatter.DefaultStartFormat)} - {timer.State}";

    /// <summary>The timer as <paramref name="format"/> says, followed by <paramref name="additionalText"/> if there is some.</summary>
    public static void ShowElapsed(TimerEntry timer, string format, string action, string? additionalText, DateTimeOffset now)
    {
        var text = TimerFormatter.Format(timer, format, action, now);

        if (!string.IsNullOrEmpty(additionalText))
            text += " - " + additionalText;

        Console.Out.WriteLine(text);
    }
}
