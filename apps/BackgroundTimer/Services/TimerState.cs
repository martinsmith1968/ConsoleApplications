namespace BackgroundTimer.Services;

public enum TimerState
{
    /// <summary>Running: the time is being counted.</summary>
    Active = 1,

    /// <summary>Paused: the time so far is kept, but it isn't being counted.</summary>
    Inactive
}
