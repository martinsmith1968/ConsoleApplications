using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Start a named Stopwatch")]
public sealed class StartCommand : Command<StartCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "start";

    public sealed class Settings : NamedTimerSettings
    {
        [Description("Start it again, even if there is one with that name already (which is lost)")]
        [CommandOption("-f|--Force", isRequired: false)]
        [DefaultValue(false)]
        public bool Force { get; set; }

        [Description("Don't say that it has started")]
        [CommandOption("-q|--Quiet", isRequired: false)]
        [DefaultValue(false)]
        public bool Quiet { get; set; }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "start", "build" ] },
            { [ "start", "build", "-f", "-q" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var store = settings.Store;
        if (settings.VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();
        TimerEntry timer = null!;

        store.Update(timers =>
        {
            if (timers.Find(settings.Name) is not null)
            {
                if (!settings.Force)
                    throw new InvalidOperationException($"Stopwatch '{settings.Name}' already exists");

                timers.Remove(settings.Name);
            }

            timer = TimerEntry.StartNew(settings.Name, now);
            timers.Add(timer);

            return true;
        });

        if (!settings.Quiet)
            Console.Out.WriteLine($"{timer.Name} started at {TimerFormatter.FormatTime(now.ToLocalTime(), "%H:%M:%S")}");

        return 0;
    }
}
