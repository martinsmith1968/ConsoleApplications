namespace TextViewer.Services;

/// <summary>The text to view, and what it is called. A file can also grow (see <see cref="Tail"/>); text read from standard input can't.</summary>
internal sealed class TextSource
{
    /// <summary>What the viewer calls it - and, for a file, where the syntax highlighting finds the extension</summary>
    public string Name { get; }

    public string Text { get; }

    /// <summary>Reads what is added to the file - null if the text didn't come from a file</summary>
    public TailReader? Tail { get; }

    private TextSource(string name, string text, TailReader? tail)
    {
        Name = name;
        Text = text;
        Tail = tail;
    }

    public static TextSource FromFile(string path)
    {
        var tail = new TailReader(path);

        return new TextSource(Path.GetFileName(path), tail.ReadAll(), tail);
    }

    public static TextSource FromText(string name, string text) => new(name, text, null);
}
