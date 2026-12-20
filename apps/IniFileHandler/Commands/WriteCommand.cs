using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using IniFileHandler.Services;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

[Description("Write a key's value to a section of an INI file (adding the key or section, or the file, if needed)")]
public sealed class WriteCommand : Command<WriteCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "write";

    public sealed class Settings : IniKeySettings
    {
        [Description("The Value to write")]
        [CommandOption("-v|--Value", isRequired: true)]
        public string Value { get; set; } = string.Empty;

        [Description("Create the file if it doesn't exist (the folder must)")]
        [CommandOption("-c|--CreateFile", isRequired: false)]
        [DefaultValue(false)]
        public bool CreateFile { get; set; }

        protected override bool FileMustExist => !CreateFile;
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.ini", "-s", "Database", "-k", "Server", "-v", "localhost" ] },
            { [ GetCommandName(), "-f", "new.ini", "-s", "Database", "-k", "Server", "-v", "localhost", "-c" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        // Read, change and write back under one lock, so a concurrent write can't be silently overwritten
        IniFileService.UpdateFile(
            settings.FileNameInfo.FullName,
            data => IniFileService.SetValue(data, settings.SectionName, settings.KeyName, settings.Value),
            createIfMissing: settings.CreateFile);

        return 0;
    }
}
