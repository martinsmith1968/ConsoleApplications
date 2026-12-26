using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;
using Tommy;
using TomlFileHandler.Services;

namespace TomlFileHandler.Commands;

[Description("Set a value in a TOML file (creating the file, if asked to)")]
public sealed class SetCommand : Command<SetCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "set";

    public sealed class Settings : TomlValueSettings
    {
        [Description("The value to set")]
        [CommandOption("-v|--Value", isRequired: true)]
        public string Value { get; set; } = string.Empty;

        [Description("Create the file if it doesn't exist (the folder must)")]
        [CommandOption("-c|--CreateFile", isRequired: false)]
        [DefaultValue(false)]
        public bool CreateFile { get; set; }

        protected override bool FileMustExist => !CreateFile;

        public override ValidationResult Validate()
        {
            return ValueIndex is < 0
                ? ValidationResult.Error($"{nameof(ValueIndex)} must be 0 or greater")
                : base.Validate();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database", "-n", "server", "-v", "localhost" ] },
            { [ GetCommandName(), "-f", "new.toml", "-s", "database", "-n", "server", "-v", "localhost", "-c" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = settings.FileNameInfo.Exists
            ? TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName)
            : new TomlTable();

        TommyTOMLFileService.SetTomlValue(table, settings.SectionName, settings.KeyName, settings.ValueIndex, settings.Value);

        TommyTOMLFileService.WriteFile(table, settings.FileNameInfo.FullName);

        return 0;
    }
}
