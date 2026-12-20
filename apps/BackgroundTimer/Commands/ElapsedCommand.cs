using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Show how long a Stopwatch has run so far, without interrupting it")]
public sealed class ElapsedCommand : Command<ElapsedCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "elapsed";

    public sealed class Settings : NamedTimerSettings
    {
        [Description("The format to show the elapsed time in - with {name}, {action}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
        [CommandOption("-e|--ElapsedTimeFormat", isRequired: false)]
        [DefaultValue(TimerFormatter.DefaultStateFormat)]
        public string ElapsedTimeFormat { get; set; } = TimerFormatter.DefaultStateFormat;

        [Description("Text to add to the end of the output")]
        [CommandOption("-a|--AdditionalText", isRequired: false)]
        public string? AdditionalText { get; set; }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "elapsed", "build" ] },
            { [ "elapsed", "build", "-a", "Compiled" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var store = settings.Store;
        if (settings.VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var timer = store.Read().Get(settings.Name);

        if (settings.VerboseOutput)
            TimerOutput.ShowTimer(timer);

        TimerOutput.ShowElapsed(timer, settings.ElapsedTimeFormat, string.Empty, settings.AdditionalText, Clock.Now());

        return 0;
    }
}
