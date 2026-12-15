using System.Text;
using System.Text.RegularExpressions;
using IniParser.Model;
using IniParser.Parser;

namespace IniFileHandler.Services;

public static class IniFileService
{
    /// <summary>How long to wait for another process to finish with a file before giving up.</summary>
    public static readonly TimeSpan DefaultLockTimeout = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(25);

    /// <summary>
    /// Reads and parses a file. Waits (up to <paramref name="lockTimeout"/>) if another process is part way through
    /// updating it, so a value is never read from a half written file.
    /// </summary>
    public static IniData ReadFile(string path, TimeSpan? lockTimeout = null)
    {
        using var stream = OpenWithRetry(path, FileMode.Open, FileAccess.Read, FileShare.Read, lockTimeout ?? DefaultLockTimeout);

        var content = ReadContent(stream);

        return Parse(content.Text, content.NewLine);
    }

    /// <summary>
    /// Reads a file, applies <paramref name="update"/> to it and writes it back, holding an exclusive lock on the
    /// file for the whole of that time. This stops two processes updating the file at once from silently losing
    /// each other's changes (the second waits - up to <paramref name="lockTimeout"/> - for the first to finish, then
    /// reads the file it left behind). If <paramref name="update"/> throws, the file is left untouched (but for a file that
    /// <paramref name="createIfMissing"/> just created, which is left empty).
    /// The file's encoding (including whether it has a byte order mark) and line endings are preserved.
    /// </summary>
    /// <exception cref="IOException">The file stayed locked by another process for longer than the timeout.</exception>
    public static void UpdateFile(string path, Action<IniData> update, TimeSpan? lockTimeout = null, bool createIfMissing = false)
    {
        TryUpdateFile(
            path,
            data =>
            {
                update(data);
                return true;
            },
            lockTimeout,
            createIfMissing);
    }

    /// <summary>
    /// As <see cref="UpdateFile"/>, but <paramref name="update"/> says whether it changed anything: if it returns false the
    /// file is not written at all (so it keeps every byte it had).
    /// </summary>
    public static void TryUpdateFile(string path, Func<IniData, bool> update, TimeSpan? lockTimeout = null, bool createIfMissing = false)
    {
        using var stream = OpenWithRetry(path, createIfMissing ? FileMode.OpenOrCreate : FileMode.Open, FileAccess.ReadWrite, FileShare.None, lockTimeout ?? DefaultLockTimeout);

        var content = ReadContent(stream);

        var data = Parse(content.Text, content.NewLine);

        if (!update(data))
            return;

        var newText = data.ToString();

        // The parser puts a blank line before a leading comment - don't add one the file didn't have
        if (!content.Text.StartsWith(content.NewLine, StringComparison.Ordinal) && newText.StartsWith(content.NewLine, StringComparison.Ordinal))
            newText = newText[content.NewLine.Length..];

        var bytes = content.Encoding.GetPreamble().Concat(content.Encoding.GetBytes(newText)).ToArray();

        stream.SetLength(0);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush();
    }

    /// <summary>
    /// The keys in a section (or the global keys, found before any section header, if no section name is given),
    /// or null if there is no such section.
    /// </summary>
    private static KeyDataCollection? GetKeys(IniData data, string sectionName)
    {
        return string.IsNullOrEmpty(sectionName)
            ? data.Global
            : data.Sections.GetSectionData(sectionName)?.Keys;
    }

    public static bool TryGetValue(IniData data, string sectionName, string keyName, out string? value)
    {
        value = null;

        var keys = GetKeys(data, sectionName);
        if (keys is null || !keys.ContainsKey(keyName))
            return false;

        value = keys[keyName];

        return true;
    }

    /// <summary>
    /// Removes a key from a section (or from the global keys, if no section name is given).
    /// Returns false if there was no such key or section.
    /// </summary>
    public static bool RemoveKey(IniData data, string sectionName, string keyName)
    {
        var keys = GetKeys(data, sectionName);

        return keys is not null && keys.RemoveKey(keyName);
    }

    /// <summary>Whether the file has a section of that name (the global section, which has no name, is not a section).</summary>
    public static bool SectionExists(IniData data, string sectionName)
    {
        return !string.IsNullOrEmpty(sectionName) && data.Sections.ContainsSection(sectionName);
    }

    /// <summary>Removes a whole section, with all its keys. Returns false if there was no such section.</summary>
    public static bool RemoveSection(IniData data, string sectionName)
    {
        return !string.IsNullOrEmpty(sectionName) && data.Sections.RemoveSection(sectionName);
    }

    /// <summary>
    /// Every key in the file, in file order: the global keys (with an empty section name) first, then each section's.
    /// A section with no keys has no entries.
    /// </summary>
    public static IReadOnlyList<IniEntry> GetEntries(IniData data)
    {
        var entries = new List<IniEntry>();

        entries.AddRange(data.Global.Select(k => new IniEntry(string.Empty, k.KeyName, k.Value)));

        foreach (var section in data.Sections)
            entries.AddRange(section.Keys.Select(k => new IniEntry(section.SectionName, k.KeyName, k.Value)));

        return entries;
    }

    /// <summary>The message for a key (and section) that isn't in the file.</summary>
    public static string KeyNotFoundMessage(string sectionName, string keyName)
    {
        return string.IsNullOrEmpty(sectionName)
            ? $"Key not found: {keyName}"
            : $"Key not found: {keyName} (in section: {sectionName})";
    }

    /// <summary>Sets a key's value, adding the key (and the section) if it doesn't exist.</summary>
    public static void SetValue(IniData data, string sectionName, string keyName, string value)
    {
        if (!string.IsNullOrEmpty(sectionName) && !data.Sections.ContainsSection(sectionName))
            data.Sections.AddSection(sectionName);

        var keys = GetKeys(data, sectionName)!;

        keys[keyName] = value;
    }

    private sealed record FileContent(string Text, Encoding Encoding, string NewLine);

    private static FileContent ReadContent(FileStream stream)
    {
        stream.Position = 0;

        using var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = reader.ReadToEnd();

        // Keep the encoding the file had - and only write a byte order mark back if it had one
        var encoding = reader.CurrentEncoding;
        stream.Position = 0;
        var preamble = encoding.GetPreamble();
        var buffer = new byte[preamble.Length];
        var hasPreamble = preamble.Length > 0 && stream.Read(buffer, 0, buffer.Length) == buffer.Length && buffer.SequenceEqual(preamble);
        if (!hasPreamble && Equals(encoding, Encoding.UTF8))
            encoding = new UTF8Encoding(false);
        stream.Position = 0;

        var newLine = text.Contains("\r\n") ? "\r\n"
            : text.Contains('\n') ? "\n"
            : Environment.NewLine;

        return new FileContent(text, encoding, newLine);
    }

    private static IniData Parse(string text, string newLine)
    {
        var data = new IniDataParser().Parse(text);
        data.Configuration.NewLineStr = newLine;

        // The parser writes "key = value" by default - keep "key=value" if that is how the file is written
        if (UsesTightAssignment(text))
            data.Configuration.AssigmentSpacer = string.Empty;

        return data;
    }

    /// <summary>True if the first key in the file is written without spaces around the "=" (e.g. "key=value").</summary>
    private static bool UsesTightAssignment(string text)
    {
        var match = KeyValueLine.Match(text);

        return match.Success && match.Groups["before"].Length == 0 && match.Groups["after"].Length == 0;
    }

    private static readonly Regex KeyValueLine = new(
        @"^(?<key>[^\s;#\[=][^=\r\n]*?)(?<before>[ \t]*)=(?<after>[ \t]*)",
        RegexOptions.Multiline | RegexOptions.Compiled);

    /// <summary>Opens a file, retrying while it is locked by another process (but not if it is missing, etc.).</summary>
    private static FileStream OpenWithRetry(string path, FileMode mode, FileAccess access, FileShare share, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (true)
        {
            try
            {
                return new FileStream(path, mode, access, share);
            }
            catch (IOException ex) when (ex is not FileNotFoundException and not DirectoryNotFoundException and not PathTooLongException)
            {
                if (DateTime.UtcNow >= deadline)
                    throw new IOException($"The file is in use by another process: {path}", ex);

                Thread.Sleep(RetryInterval);
            }
        }
    }
}
