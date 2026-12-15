using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using Spectre.Console;
using Spectre.Console.Cli;

namespace TomlFileHandler.Commands;

public class TomlFileSettings : CommonCommandSettings
{
    [Description("The TOML file name to read")]
    [CommandOption("-f|--FileName", isRequired: true)]
    public string FileName { get; set; } = null!;

    public FileInfo FileNameInfo => new(FileName);

    /// <summary>Whether the file has to exist already - a command that can create it says no.</summary>
    protected virtual bool FileMustExist => true;

    public override ValidationResult Validate()
    {
        if (FileNameInfo.Exists)
            return base.Validate();

        if (FileMustExist)
            return ValidationResult.Error($"{nameof(FileName)} does not exist");

        return FileNameInfo.Directory is { Exists: false }
            ? ValidationResult.Error($"The folder for {nameof(FileName)} does not exist: {FileNameInfo.DirectoryName}")
            : base.Validate();
    }
}

public class TomlSectionSettings : TomlFileSettings
{
    [Description("The TOML section to access")]
    [CommandOption("-s|--SectionName", isRequired: false)]
    public string SectionName { get; set; } = string.Empty;

    public bool HasSectionName => !string.IsNullOrWhiteSpace(SectionName);
}

public class TomlValueSettings : TomlSectionSettings
{
    [Description("The TOML Key name to access")]
    [CommandOption("-n|--KeyName", isRequired: true)]
    public string KeyName { get; set; } = null!;

    [Description("The TOML Key value index to access (For Array values)")]
    [CommandOption("-i|--ValueIndex", isRequired: false)]
    public int? ValueIndex { get; set; }

    public bool HasValueIndex => ValueIndex.HasValue;

    public override ValidationResult Validate()
    {
        // (A negative index counts back from the end of the array, which reading allows - see SetCommand)
        return string.IsNullOrWhiteSpace(KeyName)
            ? ValidationResult.Error($"{nameof(KeyName)} must be specified")
            : base.Validate();
    }
}
