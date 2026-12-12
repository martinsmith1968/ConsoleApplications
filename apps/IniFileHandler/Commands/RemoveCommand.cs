using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Remove a whole section, and all its keys, from an INI file")]
public sealed class RemoveCommand : Command<RemoveCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "remove";

    public sealed class Settings : IniFileSettings
    {
        // Unlike the other commands there is no "global section" default - removing it would remove every key before the first section
        [Description("The Section name to remove")]
        [CommandOption("-s|--SectionName", isRequired: true)]
        public string SectionName { get; set; } = null!;
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        // Throwing from the update leaves the file untouched, so a missing section doesn't rewrite it
        IniFileService.UpdateFile(
            settings.FileNameInfo.FullName,
            data =>
            {
                if (!IniFileService.RemoveSection(data, settings.SectionName))
                    throw new KeyNotFoundException($"Section not found: {settings.SectionName}");
            });

        return 0;
    }
}
