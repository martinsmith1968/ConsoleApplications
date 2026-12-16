using Terminal.Gui.Editor;

namespace TextViewer.UI;

internal static class FindRunner
{
    /// <summary>Selects the next (or previous) match of the remembered text, wrapping around the document. False when there is none.</summary>
    public static bool Find(Editor editor, FindState state, bool forwards)
    {
        if (string.IsNullOrEmpty(state.Text))
            return false;

        return forwards
            ? editor.FindNext(state.Text, state.MatchCase, wrapAround: true)
            : editor.FindPrevious(state.Text, state.MatchCase, wrapAround: true);
    }
}
