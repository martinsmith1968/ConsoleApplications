using BackgroundTimer.Services;
using DotMake.CommandLine;

namespace BackgroundTimer.Commands;

/// <summary>
/// Options for every command: where the timers are kept, and how much to say. The Spectre version of this
/// derives from CommonCommandSettings, which adds the --ignore-*-arguments-file options; DotMake has no
/// equivalent of the .options files, so there is nothing to inherit from here.
/// </summary>
/// <remarks>
/// DotMake's source generator reads options from base classes, so plain inheritance ports across unchanged.
/// The alternative is a recursive option on the root command (<c>[CliOption(Recursive = true)]</c>), which
/// Spectre has no answer to at all.
/// </remarks>
public abstract class TimerSettings
{
    [CliOption(Aliases = ["--df"], Required = false, Description = "The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)")]
    public string? DataFileName { get; set; }

    [CliOption(Aliases = ["-v"], Description = "Show more of what is being done")]
    public bool VerboseOutput { get; set; }

    public TimerStore Store => new(string.IsNullOrWhiteSpace(DataFileName) ? TimerStore.DefaultPath : Path.GetFullPath(DataFileName));
}

/// <summary>Options for a command that works on one timer.</summary>
public abstract class NamedTimerSettings : TimerSettings
{
    [CliArgument(Name = "name", Description = "The name of the Stopwatch - anything that makes sense in the output (not case sensitive)", Required = true)]
    public string Name { get; set; } = null!;
}
