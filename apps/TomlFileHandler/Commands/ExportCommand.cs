using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console.Cli;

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
        [CommandOption("-t|--FormatType", isRequired: true)]
        public ExportFormatType FormatType { get; set; }
    }

    // TODO
    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
