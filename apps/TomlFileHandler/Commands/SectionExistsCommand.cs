using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console.Cli;
using TomlFileHandler.Services;

namespace TomlFileHandler.Commands;

[Description("Check whether a section exists in a TOML file (exit code 0 if it does, 1 if not - nothing is printed)")]
public sealed class SectionExistsCommand : Command<SectionExistsCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "SectionExists";

    public sealed class Settings : TomlFileSettings
    {
        [Description("The TOML section to look for")]
        [CommandOption("-s|--SectionName", isRequired: true)]
        public string SectionName { get; set; } = null!;
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database" ] },
        };
    }

    public static string[] GetNotes() =>
    [
        "The exit code is 0 if the section exists and 1 if it doesn't, so it can be used in a script's if / ||. Nothing is printed.",
    ];

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName);

        return TommyTOMLFileService.SectionExists(table, settings.SectionName) ? 0 : 1;
    }
}
