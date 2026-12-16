using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using Spectre.Console;
using Spectre.Console.Cli;
using TextViewer.Services;
using TextViewer.UI;

// ReSharper disable InconsistentNaming

namespace TextViewer.Commands;

public sealed class ViewCommand : Command<ViewCommand.Settings>
{
    public const int DefaultTabWidth = 4;
    public const int MaxTabWidth = 16;

    public sealed class Settings : CommonCommandSettings
    {
        [Description("The text file to view")]
        [CommandArgument(0, "<filename>")]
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

        public override ValidationResult Validate()
        {
            if (string.IsNullOrWhiteSpace(FileName))
                return ValidationResult.Error("A filename must be specified");

            if (!File.Exists(FileName))
                return ValidationResult.Error($"File not found: {FileName}");

            if (Tabs < 1 || Tabs > MaxTabWidth)
                return ValidationResult.Error($"{nameof(Tabs)} must be between 1 and {MaxTabWidth}");

            if (Line < 1)
                return ValidationResult.Error($"{nameof(Line)} must be 1 or more (the first line is 1)");

            if (Column < 1)
                return ValidationResult.Error($"{nameof(Column)} must be 1 or more (the first column is 1)");

            if (!SyntaxSelector.IsValid(Syntax))
                return ValidationResult.Error($"{nameof(Syntax)} must be {SyntaxSelector.Auto}, {SyntaxSelector.None} or one of: {string.Join(", ", SyntaxSelector.Languages)}");

            return ValidationResult.Success();
        }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var path = Path.GetFullPath(settings.FileName);

        // The full screen viewer needs a real terminal - when redirected, behave like "type" and just write the (formatted) text
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            PlainTextRenderer.Write(Console.Out, File.ReadLines(path), settings.LineNumbers, settings.Tabs);
            return 0;
        }

        ViewerApp.Run(path, settings.LineNumbers, settings.Tabs, settings.Syntax, settings.Line, settings.Column);

        return 0;
    }
}
