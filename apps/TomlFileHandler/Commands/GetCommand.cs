using System.ComponentModel;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console.Cli;
using TomlFileHandler.Exceptions;
using TomlFileHandler.Services;
using TomlFileHandler.Types;
using Tommy;

namespace TomlFileHandler.Commands;

[Description("Get a value from a TOML file")]
public sealed class GetCommand : Command<GetCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "get";

    public sealed class Settings : TomlValueSettings
    {
        [Description("The specific Data Type to expect (Default: String)")]
        [CommandOption("-t|--type", isRequired: false)]
        [DefaultValue(TOMLDataType.String)]
        public TOMLDataType DataType { get; set; } = TOMLDataType.String;

        [Description("How to format the value before output")]
        [CommandOption("--fmt|--Format", isRequired: false)]
        public string? Format { get; set; }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database", "-n", "server" ] },
            { [ GetCommandName(), "-f", "settings.toml", "-s", "database", "-n", "ports", "-i", "2" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var table = TommyTOMLFileService.ReadFile(settings.FileNameInfo.FullName);

        try
        {
            Console.Out.WriteLine(ConvertAndFormatNodeValue(table, settings));
        }
        catch (ArgumentOutOfRangeException) when (settings.HasValueIndex)
        {
            throw new ReturnCodeException(1, $"Cannot access Index: {settings.ValueIndex} - '{settings.KeyName}' is not an array");
        }

        return 0;
    }

    private static string ConvertAndFormatNodeValue(TomlTable table, Settings s)
    {
        var node = TommyTOMLFileService.GetTomlNode(table, s.SectionName, s.KeyName, s.ValueIndex);
        if (node == null)
            throw new ReturnCodeException(1, TommyTOMLFileService.KeyNotFoundMessage(s.SectionName, s.KeyName, s.ValueIndex));

        // Only the string case is nullable - a node that exists can still format itself as null
        object? value = s.DataType switch
        {
            TOMLDataType.Int => TommyTOMLFileService.GetTomlValueAsInt(table, s.SectionName, s.KeyName, s.ValueIndex),
            TOMLDataType.Long => TommyTOMLFileService.GetTomlValueAsLong(table, s.SectionName, s.KeyName, s.ValueIndex),
            TOMLDataType.Bool => TommyTOMLFileService.GetTomlValueAsBool(table, s.SectionName, s.KeyName, s.ValueIndex),
            TOMLDataType.Float => TommyTOMLFileService.GetTomlValueAsFloat(table, s.SectionName, s.KeyName, s.ValueIndex),
            TOMLDataType.DateTime => TommyTOMLFileService.GetTomlValueAsDateTime(table, s.SectionName, s.KeyName, s.ValueIndex),
            TOMLDataType.DateTimeOffset => TommyTOMLFileService.GetTomlValueAsDateTimeOffset(table, s.SectionName, s.KeyName, s.ValueIndex),
            _ => TommyTOMLFileService.GetTomlValue(table, s.SectionName, s.KeyName, s.ValueIndex)
        };

        var result = string.IsNullOrWhiteSpace(s.Format)
            ? value?.ToString()
            : string.Format("{0:" + s.Format + "}", value);

        return result ?? string.Empty;
    }
}
