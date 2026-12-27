using DotMake.CommandLine;

namespace BackgroundTimer.Commands;

/// <summary>
/// The app itself - the root command, which does nothing on its own but hold the subcommands (it has no Run
/// method, so running the app with no arguments shows its help).
/// </summary>
/// <remarks>
/// The Spectre version has no equivalent class: the app's description comes from the assembly, and the
/// commands are registered in Program.cs. Here the description lives on the root command, and Children does
/// the registering - each command could instead name this class as its Parent, but then the help lists them
/// alphabetically rather than in this order.
/// </remarks>
[CliCommand(
    Description = "Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script",
    NameCasingConvention = CliNameCasingConvention.PascalCase,
    ShortFormAutoGenerate = CliNameAutoGenerate.None,
    Children =
    [
        typeof(ListCommand),
        typeof(StartCommand),
        typeof(StopCommand),
        typeof(CancelCommand),
        typeof(ElapsedCommand),
        typeof(PauseCommand),
        typeof(ResumeCommand),
        typeof(PurgeCommand),
    ])]
public class BackgroundTimerCommand;
