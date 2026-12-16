namespace TextViewer.Services;

/// <summary>The text to view, and what it is called. A file can grow (see <see cref="Tail"/>), and text from standard input arrives over time (see <see cref="Stream"/>).</summary>
internal sealed class TextSource
{
    /// <summary>What the viewer calls it - and, for a file, where the syntax highlighting finds the extension</summary>
    public string Name { get; }

    /// <summary>What there is to start with - nothing, for a stream</summary>
    public string Text { get; }

    /// <summary>Reads what is added to the file - null if the text didn't come from a file</summary>
    public TailReader? Tail { get; }

    /// <summary>Delivers the rest of the text as it arrives, until it ends - null if the text didn't come from a stream</summary>
    public TextReader? Stream { get; }

    private TextSource(string name, string text, TailReader? tail, TextReader? stream)
    {
        Name = name;
        Text = text;
        Tail = tail;
        Stream = stream;
    }

    public static TextSource FromFile(string path)
    {
        var tail = new TailReader(path);

        return new TextSource(Path.GetFileName(path), tail.ReadAll(), tail, null);
    }

    /// <summary>Text that arrives as it is written (what is piped in) - the viewer reads it, a bit at a time, until the reader says it is at the end</summary>
    public static TextSource FromStream(string name, TextReader stream) => new(name, "", null, stream);
}
