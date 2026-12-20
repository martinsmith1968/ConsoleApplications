using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using Spectre.Console;
using Spectre.Console.Cli;

namespace IniFileHandler.Commands;

/// <summary>Settings for a command that works on a whole INI file.</summary>
public class IniFileSettings : CommonCommandSettings
{
    [Description("The INI file name to access")]
    [CommandOption("-f|--FileName", isRequired: true)]
    public string FileName { get; set; } = null!;

    public FileInfo FileNameInfo => new(FileName);

    /// <summary>Whether the file has to exist already - a command that can create it says no.</summary>
    protected virtual bool FileMustExist => true;

    public override ValidationResult Validate()
    {
        FileInfo fileInfo;
        try
        {
            fileInfo = FileNameInfo;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return ValidationResult.Error($"Invalid {nameof(FileName)}: {FileName}");
        }

        if (!fileInfo.Exists)
        {
            if (FileMustExist)
                return ValidationResult.Error($"{nameof(FileName)} does not exist: {FileName}");

            if (fileInfo.Directory is { Exists: false })
                return ValidationResult.Error($"The folder for {nameof(FileName)} does not exist: {fileInfo.DirectoryName}");
        }

        return base.Validate();
    }
}

/// <summary>Settings for a command that works on a section of an INI file - or the global section, if none is given.</summary>
public class IniSectionSettings : IniFileSettings
{
    [Description("The Section name to access (Default: the global section, i.e. keys before any section)")]
    [CommandOption("-s|--SectionName", isRequired: false)]
    public string SectionName { get; set; } = string.Empty;
}

/// <summary>Settings for a command that works on a single key of an INI file.</summary>
public class IniKeySettings : IniSectionSettings
{
    [Description("The Key name to access")]
    [CommandOption("-k|--KeyName", isRequired: true)]
    public string KeyName { get; set; } = null!;

    public override ValidationResult Validate()
    {
        return string.IsNullOrWhiteSpace(KeyName)
            ? ValidationResult.Error($"{nameof(KeyName)} must be specified")
            : base.Validate();
    }
}
