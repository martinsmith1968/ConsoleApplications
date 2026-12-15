using System.ComponentModel;
using System.Text;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

public enum ExportFormatType
{
    Csv = 1,
    Json
}

[Description("Export the whole contents of an INI file to another format - CSV (Section, Key, Value) or JSON (an object for each section)")]
public sealed class ExportCommand : Command<ExportCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "export";

    public sealed class Settings : IniFileSettings
    {
        [Description("The format to export to")]
        [CommandOption("-t|--FormatType", isRequired: false)]
        [DefaultValue(ExportFormatType.Csv)]
        public ExportFormatType FormatType { get; set; } = ExportFormatType.Csv;

        [Description("The file to write the export to (Default: write it to the console)")]
        [CommandOption("-o|--OutputFileName", isRequired: false)]
        public string? OutputFileName { get; set; }

        [Description("Replace the output file if it already exists")]
        [CommandOption("--overwrite", isRequired: false)]
        [DefaultValue(false)]
        public bool Overwrite { get; set; }

        public override ValidationResult Validate()
        {
            if (!string.IsNullOrWhiteSpace(OutputFileName))
            {
                try
                {
                    if (File.Exists(Path.GetFullPath(OutputFileName)) && !Overwrite)
                        return ValidationResult.Error($"Output file already exists (use --overwrite to replace it): {OutputFileName}");
                }
                catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
                {
                    return ValidationResult.Error($"Invalid {nameof(OutputFileName)}: {OutputFileName}");
                }
            }

            return base.Validate();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini" ] },
            { [ GetCommandName(), "-f", "settings.ini", "-t", "Csv", "-o", "settings.csv" ] },
            { [ GetCommandName(), "-f", "settings.ini", "-t", "Json" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var data = IniFileService.ReadFile(settings.FileNameInfo.FullName);

        var text = settings.FormatType switch
        {
            ExportFormatType.Csv => CsvExporter.ToCsv(IniFileService.GetEntries(data)),
            ExportFormatType.Json => JsonExporter.ToJson(IniFileService.GetEntries(data)),
            _ => throw new ArgumentException($"Unsupported format: {settings.FormatType}", nameof(settings))
        };

        if (string.IsNullOrWhiteSpace(settings.OutputFileName))
            Console.Out.Write(text);
        else
            File.WriteAllText(settings.OutputFileName, text, new UTF8Encoding(false));

        return 0;
    }
}
