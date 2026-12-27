using System.CommandLine;
using System.CommandLine.Parsing;
using BackgroundTimer.Services;

namespace BackgroundTimer.Commands;

/// <remarks>
/// The "exactly one of Days or Hours" rule is hand-written here, as it is in the Spectre version's
/// <c>Settings.Validate()</c>. System.CommandLine has no equivalent of DotMake's <c>RequiredGroups</c>, so
/// there is nothing to replace it with and nothing in the help to say the rule exists - but
/// <see cref="Command.Validators"/> does run as part of parsing, so the check lands as a parse error rather
/// than inside the command, which is where DotMake's remaining checks had to go.
/// </remarks>
public sealed class PurgeCommand : TimerCommand
{
    private readonly Option<int?> _days = new("-d", "--Days")
    {
        Description = "Remove Stopwatches started before this many days ago (counting from the start of today)",
    };

    private readonly Option<int?> _hours = new("-H", "--Hours")
    {
        Description = "Remove Stopwatches started before this many hours ago",
    };

    private readonly Option<TimerState?> _state = new("-s", "--State")
    {
        Description = "Only remove Stopwatches in this state",
    };

    public PurgeCommand()
        : base("purge", "Purge old Stopwatches - those left behind by scripts that never stopped them")
    {
        Add(_days);
        Add(_hours);
        Add(_state);

        Examples = ["-d 30", "-H 12 -s Inactive"];

        Validators.Add(Validate);

        SetAction(Run);
    }

    private void Validate(CommandResult result)
    {
        var days = result.GetValue(_days);
        var hours = result.GetValue(_hours);

        if (days is < 0)
            result.AddError("Days must be 0 or greater");
        else if (hours is < 0)
            result.AddError("Hours must be 0 or greater");
        else if (days.HasValue && hours.HasValue)
            result.AddError("Only one of Days or Hours can be given");
        else if (!days.HasValue && !hours.HasValue)
            result.AddError("One of Days or Hours must be given");
    }

    private int Run(ParseResult parseResult)
    {
        var days = parseResult.GetValue(_days);
        var hours = parseResult.GetValue(_hours);
        var state = parseResult.GetValue(_state);
        var verbose = IsVerbose(parseResult);
        var output = parseResult.InvocationConfiguration.Output;

        var store = StoreFrom(parseResult);
        if (verbose)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();

        // Days count from the start of today (so "1 day" is everything before yesterday began), hours from this moment
        var threshold = days is { } value
            ? new DateTimeOffset(now.Date, now.Offset).AddDays(-value)
            : now.AddHours(-hours!.Value);

        if (verbose)
        {
            output.WriteLine($"Purging all Stopwatches started before: {TimerFormatter.FormatTime(threshold, TimerFormatter.DefaultStartFormat)}" +
                             (state.HasValue ? $" with State: {state}" : string.Empty));
            output.WriteLine();
        }

        var deleted = 0;

        store.Update(timers =>
        {
            foreach (var timer in timers.OrderBy(t => t.Started).ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList())
            {
                if (timer.Started >= threshold)
                {
                    if (verbose)
                        output.WriteLine($"Ignoring: {TimerOutput.Describe(timer)} - started after the threshold");

                    continue;
                }

                if (state.HasValue && timer.State != state)
                {
                    if (verbose)
                        output.WriteLine($"Ignoring: {TimerOutput.Describe(timer)} - the state does not match");

                    continue;
                }

                output.WriteLine($"Deleting: {TimerOutput.Describe(timer)}");
                timers.Remove(timer);
                deleted++;
            }

            return deleted > 0;
        });

        output.WriteLine();
        output.WriteLine($"Stopwatches deleted: {deleted}");

        return 0;
    }
}
