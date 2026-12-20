using System.Text.Json.Serialization;

namespace BackgroundTimer.Services;

/// <summary>A named timer, as it is kept in the data file.</summary>
public sealed class TimerEntry
{
    public string Name { get; set; } = string.Empty;

    /// <summary>When it was started (not when it was last resumed).</summary>
    public DateTimeOffset Started { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TimerState State { get; set; } = TimerState.Inactive;

    /// <summary>The time counted before the current run (a timer that is paused and resumed has several).</summary>
    public double AccumulatedSeconds { get; set; }

    /// <summary>When the current run began - only while the timer is <see cref="TimerState.Active"/>.</summary>
    public DateTimeOffset? ResumedAt { get; set; }

    /// <summary>A new timer, running from <paramref name="now"/>.</summary>
    public static TimerEntry StartNew(string name, DateTimeOffset now) => new()
    {
        Name = name,
        Started = now,
        State = TimerState.Active,
        ResumedAt = now,
    };

    public bool CanPause => State == TimerState.Active;

    public bool CanResume => State == TimerState.Inactive;

    /// <summary>The time counted so far - including the current run, if there is one.</summary>
    public TimeSpan GetElapsed(DateTimeOffset now)
    {
        var elapsed = TimeSpan.FromSeconds(AccumulatedSeconds);

        if (State == TimerState.Active && ResumedAt is { } resumedAt)
            elapsed += Max(now - resumedAt, TimeSpan.Zero);   // (a clock put back doesn't take time off)

        return elapsed;
    }

    /// <summary>Banks the time of the current run and stops counting. Does nothing to a timer that isn't running.</summary>
    public void Pause(DateTimeOffset now)
    {
        if (State == TimerState.Active)
            AccumulatedSeconds = GetElapsed(now).TotalSeconds;

        State = TimerState.Inactive;
        ResumedAt = null;
    }

    /// <summary>Starts counting again. Does nothing to a timer that is running.</summary>
    public void Resume(DateTimeOffset now)
    {
        if (State == TimerState.Active)
            return;

        State = TimerState.Active;
        ResumedAt = now;
    }

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;
}
