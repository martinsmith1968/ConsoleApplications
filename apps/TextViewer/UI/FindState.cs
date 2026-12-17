namespace TextViewer.UI;

/// <summary>Where the current match is among all of them</summary>
/// <param name="Index">Which match it is, counting from 1</param>
/// <param name="Total">How many there are - or how many were counted, if <paramref name="Capped"/></param>
/// <param name="Start">Where the match starts in the text, which says whether it is still the one selected</param>
internal sealed record MatchPosition(int Index, int Total, bool Capped, int Start)
{
    /// <summary>"3 of 17" - or "3 of 10000+" if there are more than were counted</summary>
    public override string ToString() => $"{Index} of {Total}{(Capped ? "+" : "")}";
}

/// <summary>What was last searched for - remembered so F3 / Shift+F3 work after the dialog is closed, and the dialog can be re-opened as it was.</summary>
internal sealed class FindState
{
    public string Text { get; set; } = "";
    public bool MatchCase { get; set; }
    public bool WholeWord { get; set; }
    public bool Regex { get; set; }

    /// <summary>The match found last - null if there was none, or there hasn't been a search</summary>
    public MatchPosition? Current { get; set; }

    /// <summary>Raised when a search has finished, so the status bar can say where the match is</summary>
    public event Action? SearchFinished;

    public void RaiseSearchFinished() => SearchFinished?.Invoke();
}