using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Resume a paused Stopwatch")]
public sealed class ResumeCommand : Command<ResumeCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "resume";

    public sealed class Settings : NamedTimerSettings
    {
        [Description("Show the elapsed time")]
        [CommandOption("-s|--ShowElapsedTime", isRequired: false)]
        [DefaultValue(false)]
        public bool ShowElapsedTime { get; set; } = false;

        [Description("The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
        [CommandOption("-e|--ElapsedTimeFormat", isRequired: false)]
        [DefaultValue(TimerFormatter.DefaultStateFormat)]
        public string ElapsedTimeFormat { get; set; } = TimerFormatter.DefaultStateFormat;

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
            { [ "resume", "build" ] },
            { [ "resume", "build", "-s" ] },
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

            if (!timer.CanResume && !settings.IgnoreInvalidState)
                throw new InvalidOperationException($"Stopwatch '{timer.Name}' is not in the correct state to resume - {timer.State}");

            timer.Resume(now);

            Console.Out.WriteLine($"{timer.Name} resumed");

            if (settings.ShowElapsedTime)
                TimerOutput.ShowElapsed(timer, settings.ElapsedTimeFormat, "resumed", settings.AdditionalText, now);

            return true;
        });

        return 0;
    }
}
