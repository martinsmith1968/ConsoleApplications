namespace TextViewer.UI;

/// <summary>What was last searched for - remembered so F3 / Shift+F3 work after the dialog is closed, and the dialog can be re-opened as it was.</summary>
internal sealed class FindState
{
    public string Text { get; set; } = "";
    public bool MatchCase { get; set; }
}
