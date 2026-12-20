using Terminal.Gui.App;
using TextViewer.Services;

namespace TextViewer.UI;

/// <summary>How the viewer starts</summary>
/// <param name="Syntax">Auto, None or a language name - see <see cref="SyntaxSelector"/></param>
/// <param name="Line">The line to start on, counting from 1 (the last line if there are fewer)</param>
/// <param name="Column">The column to start at, counting from 1 (the end of the line if it is shorter)</param>
/// <param name="Follow">Start at the end, and keep up with the file as it grows (a file only)</param>
/// <param name="Encoding">What the text was asked to be read as (Auto, or a name) - the source has been read that way already; this is what the Encoding dialog starts with</param>
internal sealed record ViewerOptions(
    bool LineNumbers = false,
    int TabWidth = 4,
    string Syntax = SyntaxSelector.Auto,
    int Line = 1,
    int Column = 1,
    bool Follow = false,
    string Encoding = EncodingSelector.Auto)
{
    /// <summary>Where copied text goes - the terminal's own clipboard, unless something else is given (the tests give a fake one)</summary>
    public IClipboard? Clipboard { get; init; }

    /// <summary>How often a file that is being followed is checked for new text</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromMilliseconds(500);
}
