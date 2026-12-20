using Terminal.Gui.Editor;
using Terminal.Gui.Editor.Document.Search;

namespace TextViewer.UI;

/// <summary>What a search came to</summary>
/// <param name="Found">A match is selected</param>
/// <param name="Error">Why it couldn't be searched for (a regular expression that isn't one) - null if it could</param>
internal readonly record struct FindOutcome(bool Found, string? Error = null);

internal static class FindRunner
{
    private const string InvalidPattern = "Not a valid regular expression";

    private static bool IsValidRegex(string pattern)
    {
        try
        {
            _ = new System.Text.RegularExpressions.Regex(pattern);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Counting stops here, so a huge file full of matches doesn't hold the viewer up</summary>
    public const int CountLimit = 10000;

    /// <summary>
    /// Selects the next (or previous) match of what is in the <see cref="FindState"/>, wrapping around the document, and works out which match
    /// of how many it is. Every match in view is highlighted - the editor does that for whatever <see cref="Editor.SearchStrategy"/> is set.
    /// </summary>
    public static FindOutcome Find(Editor editor, FindState state, bool forwards)
    {
        state.Current = null;

        try
        {
            if (string.IsNullOrEmpty(state.Text))
                return new FindOutcome(false);

            // Checked before the editor is given it: it would draw the highlights with it on every redraw
            if (state.Regex && !IsValidRegex(state.Text))
                return new FindOutcome(false, InvalidPattern);

            try
            {
                var strategy = SearchStrategyFactory.Create(state.Text, !state.MatchCase, state.WholeWord, state.Regex ? SearchMode.RegEx : SearchMode.Normal);
                editor.SearchStrategy = strategy;

                var found = forwards ? editor.FindNext(wrapAround: true) : editor.FindPrevious(wrapAround: true);
                if (!found)
                    return new FindOutcome(false);

                state.Current = Locate(editor, strategy);

                return new FindOutcome(true);
            }
            catch (Exception e) when (e is SearchPatternException or ArgumentException)
            {
                return new FindOutcome(false, InvalidPattern);
            }
        }
        finally
        {
            state.RaiseSearchFinished();
        }
    }

    /// <summary>Which match the selection is, and how many there are (up to <see cref="CountLimit"/>)</summary>
    private static MatchPosition? Locate(Editor editor, ISearchStrategy strategy)
    {
        if (editor.Document is not { } document)
            return null;

        var snapshot = document.CreateSnapshot();
        var start = editor.SelectionStart;
        var total = 0;
        var index = 0;

        foreach (var match in strategy.FindAll(snapshot, 0, snapshot.TextLength))
        {
            total++;

            if (match.Offset == start && index == 0)
                index = total;

            if (total >= CountLimit)
                break;
        }

        return index == 0 ? null : new MatchPosition(index, total, total >= CountLimit, start);
    }
}