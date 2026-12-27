using SystemCommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

/// <summary>
/// The app itself - the root command, which does nothing on its own but hold the subcommands (it has no
/// action, so running the app with no arguments prints its help).
/// </summary>
/// <remarks>
/// The Spectre version has no equivalent class: the app's description comes from the assembly, and the
/// commands are registered in Program.cs. Here the description and the registration both live here, and the
/// commands are listed in the order the help shows them - System.CommandLine keeps the order they are added
/// in, where DotMake needed <c>Children</c> on the root to stop it sorting them alphabetically.
/// </remarks>
public sealed class BackgroundTimerCommand : AppRootCommand
{
    public BackgroundTimerCommand()
        : base("Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script")
    {
        Add(new ListCommand());
        Add(new StartCommand());
        Add(new StopCommand());
        Add(new CancelCommand());
        Add(new ElapsedCommand());
        Add(new PauseCommand());
        Add(new ResumeCommand());
        Add(new PurgeCommand());
    }
}
