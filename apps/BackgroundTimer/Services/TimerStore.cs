using System.Text;
using System.Text.Json;

namespace BackgroundTimer.Services;

/// <summary>
/// The data file: a JSON document with the timers in it. A command that changes it holds an exclusive lock on the file from
/// reading it to writing it back, so scripts that run commands at the same time can't lose each other's changes.
/// </summary>
public sealed class TimerStore(string path)
{
    /// <summary>How long to wait for another process to finish with the file before giving up.</summary>
    public static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(25);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public string Path { get; } = path;

    /// <summary>Where the timers are kept unless told otherwise: in the user's local application data.</summary>
    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MartinSmith1968",
        "BackgroundTimer",
        "BackgroundTimer.json");

    private sealed class Document
    {
        public List<TimerEntry> Timers { get; set; } = [];
    }

    /// <summary>The timers in the file - none if there is no file yet.</summary>
    public TimerList Read()
    {
        if (!File.Exists(Path))
            return [];

        using var stream = OpenWithRetry(FileMode.Open, FileAccess.Read, FileShare.Read);

        return Parse(stream);
    }

    /// <summary>
    /// Reads the timers, lets <paramref name="update"/> change them, and writes them back - under one lock. If
    /// <paramref name="update"/> throws the file is left as it was; if it returns false nothing is written.
    /// The file (and its folder) are created if there is none yet.
    /// </summary>
    public void Update(Func<TimerList, bool> update)
    {
        var folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path));
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        using var stream = OpenWithRetry(FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        var timers = Parse(stream);

        if (!update(timers))
            return;

        var json = JsonSerializer.Serialize(new Document { Timers = [.. timers] }, JsonOptions);
        var bytes = new UTF8Encoding(false).GetBytes(json);

        stream.SetLength(0);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush();
    }

    private TimerList Parse(FileStream stream)
    {
        stream.Position = 0;

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = reader.ReadToEnd();

        if (string.IsNullOrWhiteSpace(text))
            return [];

        try
        {
            return new TimerList(JsonSerializer.Deserialize<Document>(text, JsonOptions)?.Timers ?? []);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"The data file is not valid: {Path} ({ex.Message})", ex);
        }
    }

    private FileStream OpenWithRetry(FileMode mode, FileAccess access, FileShare share)
    {
        var deadline = DateTime.UtcNow + LockTimeout;

        while (true)
        {
            try
            {
                return new FileStream(Path, mode, access, share);
            }
            catch (IOException ex) when (ex is not FileNotFoundException and not DirectoryNotFoundException and not PathTooLongException)
            {
                if (DateTime.UtcNow >= deadline)
                    throw new IOException($"The data file is in use by another process: {Path}", ex);

                Thread.Sleep(RetryInterval);
            }
        }
    }
}
