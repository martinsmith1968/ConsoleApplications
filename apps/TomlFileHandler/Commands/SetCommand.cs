using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;
using TomlFileHandler.Services;

namespace TomlFileHandler.Commands;

[Description("Set a value in a TOML file")]
public sealed class SetCommand : Command<SetCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "set";

    public sealed class Settings : TomlValueSettings
    {
        [Description("The value to set")]
        [CommandOption("-v|--Value", isRequired: true)]
        public string Value { get; set; } = string.Empty;

        public override ValidationResult Validate()
        {
            return ValueIndex is < 0
                ? ValidationResult.Error($"{nameof(ValueIndex)} must be 0 or greater")
                : base.Validate();
        }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName);

        TommyTOMLFileService.SetTomlValue(table, settings.SectionName, settings.KeyName, settings.ValueIndex, settings.Value);

        TommyTOMLFileService.WriteFile(table, settings.FileNameInfo.FullName);

        return 0;
    }
}
