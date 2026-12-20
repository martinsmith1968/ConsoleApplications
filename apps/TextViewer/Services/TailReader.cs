using System.Text;

namespace TextViewer.Services;

/// <summary>
/// What <see cref="TailReader.ReadNew"/> found - the text added to the end, or (if the file was truncated or replaced) all of it again.
/// <paramref name="Missing"/> says the file isn't there at the moment (deleted, or being rotated) - it may come back.
/// </summary>
internal readonly record struct TailUpdate(string Text, bool Reset, bool Missing = false)
{
    /// <remarks>The default value has no text at all, rather than an empty string</remarks>
    public bool IsEmpty => string.IsNullOrEmpty(Text) && !Reset;
}

/// <summary>
/// Reads a file, then (on request) just what has been added to the end of it since - as <c>tail -f</c> does.
/// The file is opened afresh each time, allowing others to write to it (or delete it) meanwhile.
/// </summary>
internal sealed class TailReader
{
    private readonly string _path;
    private Encoding? _requested;
    private Decoder _decoder = Encoding.UTF8.GetDecoder();
    private long _position;
    private bool _missing;

    /// <param name="encoding">How to read it - or null to go by the byte order mark (UTF-8 if there isn't one)</param>
    public TailReader(string path, Encoding? encoding = null)
    {
        _path = path;
        _requested = encoding;
    }

    /// <summary>The encoding the text was read as - the one asked for, or what was found (UTF-8 before anything has been read)</summary>
    public Encoding CurrentEncoding { get; private set; } = Encoding.UTF8;

    /// <summary>Changes how the file is read from the next <see cref="ReadAll"/> (which the caller must do, as what was read already is as it was) - null for Auto</summary>
    public void SetEncoding(Encoding? encoding) => _requested = encoding;

    /// <summary>All of the file - in the encoding asked for, or else detecting it from the byte order mark, as <see cref="File.ReadAllText(string)"/> does (UTF-8 otherwise)</summary>
    public string ReadAll()
    {
        using var stream = Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();

        // (An encoding asked for is used as it is - though its own byte order mark, if the file has one, is skipped)
        using var reader = new StreamReader(new MemoryStream(bytes), _requested ?? Encoding.UTF8, detectEncodingFromByteOrderMarks: _requested is null);
        var text = reader.ReadToEnd();

        // A decoder remembers a character that is part way through, so one split between two reads comes out whole
        CurrentEncoding = reader.CurrentEncoding;
        _decoder = CurrentEncoding.GetDecoder();
        _position = bytes.Length;

        return text;
    }

    /// <summary>What has been added since the last read - nothing (<see cref="TailUpdate.IsEmpty"/>) if the file hasn't grown</summary>
    public TailUpdate ReadNew()
    {
        FileStream stream;
        try
        {
            stream = Open();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            _missing = true;
            return new TailUpdate("", Reset: false, Missing: true);
        }
        catch (IOException)
        {
            // Locked for the moment (a log being rotated, say) - try again next time
            return default;
        }

        using var _ = stream;

        // Back again after being deleted: a different file, so all of it is new
        if (_missing)
        {
            _missing = false;
            return new TailUpdate(ReadAll(), Reset: true);
        }

        var length = stream.Length;

        if (length < _position)
            return new TailUpdate(ReadAll(), Reset: true);

        if (length == _position)
            return default;

        stream.Position = _position;
        var bytes = new byte[length - _position];
        stream.ReadExactly(bytes);
        _position = length;

        var chars = new char[_decoder.GetCharCount(bytes, 0, bytes.Length)];
        var count = _decoder.GetChars(bytes, 0, bytes.Length, chars, 0);

        return new TailUpdate(new string(chars, 0, count), Reset: false);
    }

    private FileStream Open() => new(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
}
