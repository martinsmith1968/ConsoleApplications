using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Stop a Stopwatch, showing how long it ran, and forget it")]
public sealed class StopCommand : Command<StopCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "stop";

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
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "stop", "build" ] },
            { [ "stop", "build", "-a", "Done" ] },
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

            timer.Pause(now);

            if (settings.ShowElapsedTime)
                TimerOutput.ShowElapsed(timer, settings.ElapsedTimeFormat, "stopped", settings.AdditionalText, now);

            timers.Remove(settings.Name);

            return true;
        });

        return 0;
    }
}
