namespace BackgroundTimer.Services;

/// <summary>The timers in the data file. Names are not case sensitive.</summary>
public sealed class TimerList : List<TimerEntry>
{
    public TimerList()
    {
    }

    public TimerList(IEnumerable<TimerEntry> timers) : base(timers)
    {
    }

    public TimerEntry? Find(string name) => this.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public TimerEntry Get(string name) => Find(name) ?? throw new KeyNotFoundException($"Stopwatch '{name}' not found");

    public bool Remove(string name) => RemoveAll(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) > 0;
}
