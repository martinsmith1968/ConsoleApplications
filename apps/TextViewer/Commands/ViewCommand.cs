using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;
using TextViewer.Services;
using TextViewer.UI;

// ReSharper disable InconsistentNaming

namespace TextViewer.Commands;

public sealed class ViewCommand : Command<ViewCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => CommonCommandApp.DeriveCommandName<ViewCommand>();

    public const int DefaultTabWidth = 4;
    public const int MaxTabWidth = 16;

    public sealed class Settings : CommonCommandSettings
    {
        [Description("The text file to view, or - to view text that is piped in (which is also what happens if there is no filename, and text is piped in)")]
        [CommandArgument(0, "[filename]")]
        public string FileName { get; set; } = "";

        [Description("Show line numbers")]
        [CommandOption("-n|--LineNumbers", isRequired: false)]
        [DefaultValue(false)]
        public bool LineNumbers { get; set; }

        [Description("The width of a tab stop, in characters")]
        [CommandOption("-t|--Tabs", isRequired: false)]
        [DefaultValue(DefaultTabWidth)]
        public int Tabs { get; set; } = DefaultTabWidth;

        [Description("The line to start on (the first is 1) - or the last line, if the file is shorter")]
        [CommandOption("-l|--Line", isRequired: false)]
        [DefaultValue(1)]
        public int Line { get; set; } = 1;

        [Description("The column to start at (the first is 1) - or the end of the line, if it is shorter")]
        [CommandOption("-c|--Column", isRequired: false)]
        [DefaultValue(1)]
        public int Column { get; set; } = 1;

        [Description("Syntax highlighting: Auto (from the file's extension), None (switch it off) or the name of a language (e.g. C#, Json, XML)")]
        [CommandOption("-s|--Syntax", isRequired: false)]
        [DefaultValue(SyntaxSelector.Auto)]
        public string Syntax { get; set; } = SyntaxSelector.Auto;

        [Description("How the text is read: Auto (from the byte order mark - UTF-8 if there isn't one), or an encoding by name (utf-8, utf-16, windows-1252, iso-8859-1, ascii ...) or code page number")]
        [CommandOption("-e|--Encoding", isRequired: false)]
        [DefaultValue(EncodingSelector.Auto)]
        public string EncodingName { get; set; } = EncodingSelector.Auto;

        [Description("Start at the end, and keep up with the file (or piped in text) as it grows (like tail -f) until you move away from the end")]
        [CommandOption("-f|--Follow", isRequired: false)]
        [DefaultValue(false)]
        public bool Follow { get; set; }

        /// <summary>Whether to view what is piped in, rather than a file</summary>
        public bool UseStandardInput =>
            FileName == StandardInput.Token || (string.IsNullOrWhiteSpace(FileName) && StandardInput.IsRedirected());

        public override ValidationResult Validate()
        {
            if (UseStandardInput)
            {
                if (!StandardInput.IsRedirected())
                    return ValidationResult.Error("Nothing is piped in to view - give a filename instead");

            }
            else
            {
                if (string.IsNullOrWhiteSpace(FileName))
                    return ValidationResult.Error($"A filename must be specified (or pipe text in, or give {StandardInput.Argument} to view standard input)");

                if (!File.Exists(FileName))
                    return ValidationResult.Error($"File not found: {FileName}");
            }

            if (Tabs < 1 || Tabs > MaxTabWidth)
                return ValidationResult.Error($"{nameof(Tabs)} must be between 1 and {MaxTabWidth}");

            if (Line < 1)
                return ValidationResult.Error($"{nameof(Line)} must be 1 or more (the first line is 1)");

            if (Column < 1)
                return ValidationResult.Error($"{nameof(Column)} must be 1 or more (the first column is 1)");

            if (!EncodingSelector.IsValid(EncodingName))
                return ValidationResult.Error($"Encoding '{EncodingName}' is not known - use {EncodingSelector.Auto}, a name such as utf-8, utf-16, windows-1252, iso-8859-1 or ascii, or a code page number");

            if (!SyntaxSelector.IsValid(Syntax))
                return ValidationResult.Error($"{nameof(Syntax)} must be {SyntaxSelector.Auto}, {SyntaxSelector.None} or one of: {string.Join(", ", SyntaxSelector.Languages)}");

            return ValidationResult.Success();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "readme.md" ] },
            { [ "readme.md", "--LineNumbers" ] },
            { [ "Program.cs", "-n", "--Tabs", "2" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var useStandardInput = settings.UseStandardInput;
        EncodingSelector.TryParse(settings.EncodingName, out var encoding); // (already checked) - null is Auto

        // The full screen viewer needs a real terminal - when its output is redirected (or its input is, but not because that is the
        // text to view), behave like "type" and just write the (formatted) text
        if (Console.IsOutputRedirected || (Console.IsInputRedirected && !useStandardInput))
        {
            IEnumerable<string> lines;
            if (useStandardInput)
            {
                using var reader = StandardInput.Open(encoding);
                lines = ReadLines(reader.ReadToEnd());
            }
            else
            {
                var path = Path.GetFullPath(settings.FileName);
                lines = encoding is null ? File.ReadLines(path) : File.ReadLines(path, encoding);
            }

            PlainTextRenderer.Write(Console.Out, lines, settings.LineNumbers, settings.Tabs);
            return 0;
        }

        TextSource source;
        if (useStandardInput)
        {
            // Open it first: the viewer keeps reading the pipe while the keyboard is handed back to it
            source = TextSource.FromStream(StandardInput.Name, StandardInput.Open(encoding), encoding ?? Console.InputEncoding);
            StandardInput.ReattachKeyboard();
        }
        else
        {
            source = TextSource.FromFile(Path.GetFullPath(settings.FileName), encoding);
        }

        ViewerApp.Run(source, new ViewerOptions(settings.LineNumbers, settings.Tabs, settings.Syntax, settings.Line, settings.Column, settings.Follow, settings.EncodingName));

        return 0;
    }

    private static List<string> ReadLines(string text)
    {
        var lines = new List<string>();
        using var reader = new StringReader(text);

        while (reader.ReadLine() is { } line)
            lines.Add(line);

        return lines;
    }
}
