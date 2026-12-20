using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Pause a running Stopwatch (its time so far is kept)")]
public sealed class PauseCommand : Command<PauseCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "pause";

    public sealed class Settings : NamedTimerSettings
    {
        [Description("Show the elapsed time")]
        [CommandOption("-s|--ShowElapsedTime", isRequired: false)]
        [DefaultValue(true)]
        public bool ShowElapsedTime { get; set; } = true;

        [Description("The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
        [CommandOption("-e|--ElapsedTimeFormat", isRequired: false)]
        [DefaultValue(TimerFormatter.DefaultActionFormat)]
        public string ElapsedTimeFormat { get; set; } = TimerFormatter.DefaultActionFormat;

        [Description("Text to add to the end of the output")]
        [CommandOption("-a|--AdditionalText", isRequired: false)]
        public string? AdditionalText { get; set; }

        [Description("Don't fail if the Stopwatch is in the wrong state for this - just carry on")]
        [CommandOption("-i|--IgnoreInvalidState", isRequired: false)]
        [DefaultValue(false)]
        public bool IgnoreInvalidState { get; set; }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "pause", "build" ] },
            { [ "pause", "build", "-i" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var store = settings.Store;
        if (settings.VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        store.Update(timers =>
        {
            var timer = timers.Get(settings.Name);

            if (settings.VerboseOutput)
                TimerOutput.ShowTimer(timer);

            if (!timer.CanPause && !settings.IgnoreInvalidState)
                throw new InvalidOperationException($"Stopwatch '{timer.Name}' is not in the correct state to pause - {timer.State}");

            timer.Pause(now);

            if (settings.ShowElapsedTime)
                TimerOutput.ShowElapsed(timer, settings.ElapsedTimeFormat, "paused", settings.AdditionalText, now);

            return true;
        });

        return 0;
    }
}
