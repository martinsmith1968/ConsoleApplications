using System.Runtime.InteropServices;
using System.Text;

namespace TextViewer.Services;

/// <summary>
/// Text piped in on standard input (<c>dir | TextViewer</c>, or <c>TextViewer -</c>). The members can be replaced, so tests needn't
/// touch the real standard input.
/// </summary>
internal static class StandardInput
{
    /// <summary>What the viewer is called when it shows text from standard input</summary>
    public const string Name = "(stdin)";

    /// <summary>What is typed to mean "read standard input"</summary>
    public const string Argument = "-";

    /// <summary>
    /// What <see cref="Argument"/> is changed to before the command line is parsed - which can't take a lone "-" as an argument. It
    /// can't be a filename (the characters are not allowed in one), so it can't be mistaken for one.
    /// </summary>
    public const string Token = "<stdin>";

    /// <summary>Swaps each <see cref="Argument"/> in the command line for the <see cref="Token"/></summary>
    public static string[] Translate(string[] args) => args.Select(a => a == Argument ? Token : a).ToArray();

    public static Func<bool> IsRedirected { get; set; } = () => Console.IsInputRedirected;

    /// <summary>
    /// Opens standard input. Open it <i>before</i> <see cref="ReattachKeyboard"/>: the reader keeps hold of the pipe, whatever the standard
    /// input handle is changed to afterwards.
    /// </summary>
    /// <remarks>The encoding is what the bytes are read as - null for the console's input encoding (the byte order mark counts, if there is one)</remarks>
    public static Func<Encoding?, TextReader> Open { get; set; } = OpenConsoleInput;

    /// <summary>Gives the keyboard back to the viewer (it is still reading standard input, so it can't wait for the end of it)</summary>
    public static Action ReattachKeyboard { get; set; } = ConsoleKeyboard.Reattach;

    private static TextReader OpenConsoleInput(Encoding? encoding) =>
        new StreamReader(Console.OpenStandardInput(), encoding ?? Console.InputEncoding, detectEncodingFromByteOrderMarks: encoding is null);
}

/// <summary>
/// With standard input redirected, the console's keyboard isn't what the standard input handle points at - so the viewer would
/// get its "keys" from the end of the piped text. <c>CONIN$</c> is always the console's own input, and is made the standard input
/// handle again before the viewer starts.
/// </summary>
internal static class ConsoleKeyboard
{
    private const int StdInputHandle = -10;
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareRead = 1;
    private const uint FileShareWrite = 2;
    private const uint OpenExisting = 3;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateFileW(string fileName, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetStdHandle(int stdHandle, IntPtr handle);

    public static void Reattach()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Viewing text from standard input is only supported on Windows");

        // Deliberately never closed: it is the viewer's keyboard for as long as the process runs
        var handle = CreateFileW("CONIN$", GenericRead | GenericWrite, FileShareRead | FileShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);

        if (handle == new IntPtr(-1) || !SetStdHandle(StdInputHandle, handle))
            throw new InvalidOperationException($"There is no console to read keys from (error {Marshal.GetLastWin32Error()}), so text can't be viewed from standard input");
    }
}
