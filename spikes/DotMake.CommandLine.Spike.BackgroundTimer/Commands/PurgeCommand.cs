using BackgroundTimer.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

namespace BackgroundTimer.Commands;

/// <remarks>
/// RequiredGroups replaces the hand-written "only one of Days or Hours" / "one of Days or Hours must be given"
/// checks in the Spectre version's Settings.Validate(). The "must be 0 or greater" checks have no declarative
/// equivalent, so they stay in <see cref="Run"/>.
/// </remarks>
[CliCommand(
    Name = "purge",
    Description = "Purge old Stopwatches - those left behind by scripts that never stopped them",
    RequiredGroups = ["Age"])]
[CliExamples("-d 30", "-H 12 -s Inactive")]
public class PurgeCommand : TimerSettings
{
    [CliOption(Aliases = ["-d"], Group = "Age", Description = "Remove Stopwatches started before this many days ago (counting from the start of today)")]
    public int? Days { get; set; }

    [CliOption(Aliases = ["-H"], Group = "Age", Description = "Remove Stopwatches started before this many hours ago")]
    public int? Hours { get; set; }

    [CliOption(Aliases = ["-s"], Description = "Only remove Stopwatches in this state")]
    public TimerState? State { get; set; }

    public int Run()
    {
        if (Days is < 0)
        {
            Console.Error.WriteLine($"ERROR: {nameof(Days)} must be 0 or greater");
            return 1;
        }

        if (Hours is < 0)
        {
            Console.Error.WriteLine($"ERROR: {nameof(Hours)} must be 0 or greater");
            return 1;
        }

        var store = Store;
        if (VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        // Days count from the start of today (so "1 day" is everything before yesterday began), hours from this moment
        var threshold = Days is { } days
            ? new DateTimeOffset(now.Date, now.Offset).AddDays(-days)
            : now.AddHours(-Hours!.Value);

        if (VerboseOutput)
        {
            Console.Out.WriteLine($"Purging all Stopwatches started before: {TimerFormatter.FormatTime(threshold, TimerFormatter.DefaultStartFormat)}" +
                                  (State.HasValue ? $" with State: {State}" : string.Empty));
            Console.Out.WriteLine();
        }

        var deleted = 0;

        store.Update(timers =>
        {
            foreach (var timer in timers.OrderBy(t => t.Started).ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList())
            {
                if (timer.Started >= threshold)
                {
                    if (VerboseOutput)
                        Console.Out.WriteLine($"Ignoring: {TimerOutput.Describe(timer)} - started after the threshold");

                    continue;
                }

                if (State.HasValue && timer.State != State)
                {
                    if (VerboseOutput)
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
