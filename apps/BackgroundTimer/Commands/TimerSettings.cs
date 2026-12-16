using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.CommandLine;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

/// <summary>Settings for every command: where the timers are kept, and how much to say.</summary>
public class TimerSettings : CommonCommandSettings
{
    [Description("The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)")]
    [CommandOption("--df|--DataFileName", isRequired: false)]
    public string? DataFileName { get; set; }

    [Description("Show more of what is being done")]
    [CommandOption("-v|--VerboseOutput", isRequired: false)]
    [DefaultValue(false)]
    public bool VerboseOutput { get; set; }

    public TimerStore Store => new(string.IsNullOrWhiteSpace(DataFileName) ? TimerStore.DefaultPath : Path.GetFullPath(DataFileName));
}

/// <summary>Settings for a command that works on one timer.</summary>
public class NamedTimerSettings : TimerSettings
{
    [Description("The name of the Stopwatch - anything that makes sense in the output (not case sensitive)")]
    [CommandArgument(0, "<name>")]
    public string Name { get; set; } = null!;

    public override ValidationResult Validate()
    {
        return string.IsNullOrWhiteSpace(Name)
            ? ValidationResult.Error("The Stopwatch name must be specified")
            : base.Validate();
    }
}
