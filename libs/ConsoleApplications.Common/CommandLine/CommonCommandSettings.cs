using System.ComponentModel;
using Spectre.Console.Cli;

namespace ConsoleApplications.Common.CommandLine;

public class CommonCommandSettings : CommandSettings
{
    // Spectre only allows letters as short option names, so -! is translated to --version by ArgumentsFileExpander
    public const string VersionShortName = "!";
    public const string IgnoreDefaultArgumentsFileOptionName = "ignore-default-arguments-file";
    // Spectre only allows letters as short option names, so these are handled by ArgumentsFileExpander
    // (translated to the long option names before parsing) and added to the help output by CommonHelpProvider
    public const string IgnoreDefaultArgumentsFileShortName = "@";
    public const string IgnoreLocalArgumentsFileOptionName = "ignore-local-arguments-file";
    public const string IgnoreLocalArgumentsFileShortName = "$";

    [Description("Control whether to read the Default arguments file (if present)")]
    [CommandOption($"--{IgnoreDefaultArgumentsFileOptionName}", isRequired: false, IsHidden = false)]
    [DefaultValue(false)]
    public bool IgnoreDefaultArgumentsFile { get; set; }

    [Description("Control whether to read the Local arguments file (if present)")]
    [CommandOption($"--{IgnoreLocalArgumentsFileOptionName}", isRequired: false, IsHidden = false)]
    [DefaultValue(false)]
    public bool IgnoreLocalArgumentsFile { get; set; }
}
