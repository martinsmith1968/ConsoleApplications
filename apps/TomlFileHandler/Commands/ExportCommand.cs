using System.ComponentModel;
using System.Text;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;
using TomlFileHandler.Services;

namespace TomlFileHandler.Commands;

[Description("Export a TOML file in a different format")]
public sealed class ExportCommand : Command<ExportCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "export";

    public enum ExportFormatType
    {
        JSON = 1,
        INI
    }

    public sealed class Settings : TomlFileSettings
    {
        [Description("The format to export to")]
        [CommandOption("-t|--FormatType", isRequired: false)]
        [DefaultValue(ExportFormatType.JSON)]
        public ExportFormatType FormatType { get; set; } = ExportFormatType.JSON;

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
            { [ GetCommandName(), "-f", "settings.toml" ] },
            { [ GetCommandName(), "-f", "settings.toml", "-t", "INI", "-o", "settings.ini" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName);

        var text = settings.FormatType switch
        {
            ExportFormatType.JSON => TomlExporter.ToJson(table),
            ExportFormatType.INI => TomlExporter.ToIni(table),
            _ => throw new ArgumentException($"Unsupported format: {settings.FormatType}", nameof(settings))
        };

        if (string.IsNullOrWhiteSpace(settings.OutputFileName))
            Console.Out.Write(text);
        else
            File.WriteAllText(settings.OutputFileName, text, new UTF8Encoding(false));

        return 0;
    }
}
