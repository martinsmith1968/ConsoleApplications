using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Write a key's value to a section of an INI file (adding the key or section if needed)")]
public sealed class WriteCommand : Command<WriteCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "write";

    public sealed class Settings : IniKeySettings
    {
        [Description("The Value to write")]
        [CommandOption("-v|--Value", isRequired: true)]
        public string Value { get; set; } = string.Empty;
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database", "-k", "Server", "-v", "localhost" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        // Read, change and write back under one lock, so a concurrent write can't be silently overwritten
        IniFileService.UpdateFile(
            settings.FileNameInfo.FullName,
            data => IniFileService.SetValue(data, settings.SectionName, settings.KeyName, settings.Value));

        return 0;
    }
}
