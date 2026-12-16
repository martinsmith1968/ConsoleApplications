using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

namespace BackgroundTimer.Commands;

[Description("Purge old Stopwatches - those left behind by scripts that never stopped them")]
public sealed class PurgeCommand : Command<PurgeCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "purge";

    public sealed class Settings : TimerSettings
    {
        [Description("Remove Stopwatches started before this many days ago (counting from the start of today)")]
        [CommandOption("-d|--Days", isRequired: false)]
        public int? Days { get; set; }

        [Description("Remove Stopwatches started before this many hours ago")]
        [CommandOption("-H|--Hours", isRequired: false)]
        public int? Hours { get; set; }

        [Description("Only remove Stopwatches in this state")]
        [CommandOption("-s|--State", isRequired: false)]
        public TimerState? State { get; set; }

        public override ValidationResult Validate()
        {
            if (Days is < 0)
                return ValidationResult.Error($"{nameof(Days)} must be 0 or greater");

            if (Hours is < 0)
                return ValidationResult.Error($"{nameof(Hours)} must be 0 or greater");

            if (Days.HasValue && Hours.HasValue)
                return ValidationResult.Error($"Only one of {nameof(Days)} or {nameof(Hours)} can be given");

            if (!Days.HasValue && !Hours.HasValue)
                return ValidationResult.Error($"One of {nameof(Days)} or {nameof(Hours)} must be given");

            return base.Validate();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "purge", "-d", "30" ] },
            { [ "purge", "-H", "12", "-s", "Inactive" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var store = settings.Store;
        if (settings.VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        // Days count from the start of today (so "1 day" is everything before yesterday began), hours from this moment
        var threshold = settings.Days is { } days
            ? new DateTimeOffset(now.Date, now.Offset).AddDays(-days)
            : now.AddHours(-settings.Hours!.Value);

        if (settings.VerboseOutput)
        {
            Console.Out.WriteLine($"Purging all Stopwatches started before: {TimerFormatter.FormatTime(threshold, TimerFormatter.DefaultStartFormat)}" +
                                  (settings.State.HasValue ? $" with State: {settings.State}" : string.Empty));
            Console.Out.WriteLine();
        }

        var deleted = 0;

        store.Update(timers =>
        {
            foreach (var timer in timers.OrderBy(t => t.Started).ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList())
            {
                if (timer.Started >= threshold)
                {
                    if (settings.VerboseOutput)
                        Console.Out.WriteLine($"Ignoring: {TimerOutput.Describe(timer)} - started after the threshold");

                    continue;
                }

                if (settings.State.HasValue && timer.State != settings.State)
                {
                    if (settings.VerboseOutput)
                        Console.Out.WriteLine($"Ignoring: {TimerOutput.Describe(timer)} - the state does not match");

                    continue;
                }

                Console.Out.WriteLine($"Deleting: {TimerOutput.Describe(timer)}");
                timers.Remove(timer);
                deleted++;
            }

            return deleted > 0;
        });

        Console.Out.WriteLine();
        Console.Out.WriteLine($"Stopwatches deleted: {deleted}");

        return 0;
    }
}
