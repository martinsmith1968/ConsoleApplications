using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PrintFormat.Commands;

[Description("Formats a .NET composite format string against supplied arguments")]
public sealed class PrintFormatCommand : Command<PrintFormatCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => CommonCommandApp.DeriveCommandName<PrintFormatCommand>();

    public sealed class Settings : CommandSettings
    {
        // Spectre renders a description as markup, so no square brackets here - the placeholder braces are safe
        [Description("The Format string to use - each placeholder is {index,alignment:format} (see the examples)")]
        [CommandArgument(0, "<format>")]
        public string Format { get; set; } = string.Empty;

        [Description("The format arguments")]
        [CommandArgument(1, "<arguments>")]
        public string[] FormatArguments { get; set; } = [];

        public override ValidationResult Validate()
        {
            if (string.IsNullOrWhiteSpace(Format))
                return ValidationResult.Error($"{nameof(Format)} is required");

            if (FormatArguments.Length == 0)
                return ValidationResult.Error($"{nameof(FormatArguments)} is required");

            return base.Validate();
        }
    }

    /// <summary>
    /// What the placeholders can do, rather than a description long enough to say it: the index on its own,
    /// an alignment that pads (negative pads on the right), and a format after the colon.
    /// </summary>
    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "\"{0} is {1}\"", "Bob", "5" ] },
            { [ "\"{0,20} | {1,-20}\"", "right", "left" ] },
            { [ "\"{0,-10}{1,8:N2}\"", "Widget", "1234.5" ] },
            { [ "\"{0:N2} / {1:yyyy-MM-dd}\"", "1234.5", "2026-12-25" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var args = settings.FormatArguments
            .Select(GetBestType)
            .ToArray();
        var text = string.Format(settings.Format, args);

        Console.Out.WriteLine(text);

        return 0;
    }

    private static object GetBestType(string value)
    {
        if (decimal.TryParse(value, out var decimalResult))
            return decimalResult;

        if (int.TryParse(value, out var intResult))
            return intResult;

        if (DateOnly.TryParse(value, out var dateOnlyValue))
            return dateOnlyValue;

        if (DateTime.TryParse(value, out var dateTimeValue))
            return dateTimeValue;

        return value;
    }
}
