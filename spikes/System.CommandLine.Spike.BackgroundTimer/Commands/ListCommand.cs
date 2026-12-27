using System.CommandLine;
using System.CommandLine.Parsing;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Services;

namespace BackgroundTimer.Commands;

public enum ListOutputType
{
    /// <summary>A line for each Stopwatch, to read.</summary>
    Display = 1,

    /// <summary>CSV, for use in other tools.</summary>
    Csv,

    /// <summary>JSON, for use in other tools.</summary>
    Json,

    /// <summary>A line for each Stopwatch, as the <c>--CustomFormat</c> says.</summary>
    Custom
}

public enum ListSortField
{
    Name = 1,
    Start,
    State,
    Elapsed
}

public sealed class ListCommand : TimerCommand
{
    private readonly Option<ListOutputType> _outputType = new("-o", "--OutputType")
    {
        Description = "How to show the list: for reading, as CSV or JSON for other tools, or with your own format",
        DefaultValueFactory = _ => ListOutputType.Display,
    };

    private readonly Option<string?> _customFormat = new("--fmt", "--CustomFormat")
    {
        Description = "The format for each Stopwatch, for -o Custom - with {name}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes",
    };

    private readonly Option<ListSortField> _sortBy = new("-s", "--SortBy")
    {
        Description = "The field to put the Stopwatches in order by",
        DefaultValueFactory = _ => ListSortField.Name,
    };

    private readonly Option<bool> _sortReverse = new("-r", "--SortReverse")
    {
        Description = "Put them in reverse order",
    };

    public ListCommand()
        : base("list", "List all the Stopwatches")
    {
        Add(_outputType);
        Add(_customFormat);
        Add(_sortBy);
        Add(_sortReverse);

        Examples =
        [
            "",
            "-s Elapsed -r",
            "-o Csv",
            "-o Custom --fmt {name} started %H:%M",
        ];

        Validators.Add(Validate);

        SetAction(Run);
    }

    /// <summary>
    /// "--fmt is required for -o Custom" - one option checked against another, which nothing declarative
    /// covers in any of the three libraries.
    /// </summary>
    private void Validate(CommandResult result)
    {
        if (result.GetValue(_outputType) == ListOutputType.Custom && string.IsNullOrWhiteSpace(result.GetValue(_customFormat)))
            result.AddError($"CustomFormat is required for the output type {ListOutputType.Custom}");
    }

    private int Run(ParseResult parseResult)
    {
        var outputType = parseResult.GetValue(_outputType);
        var customFormat = parseResult.GetValue(_customFormat);
        var output = parseResult.InvocationConfiguration.Output;

        var store = StoreFrom(parseResult);
        if (IsVerbose(parseResult))
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();
        var timers = Sort(store.Read(), parseResult.GetValue(_sortBy), now);
        if (parseResult.GetValue(_sortReverse))
            timers.Reverse();

        switch (outputType)
        {
            case ListOutputType.Csv:
                output.Write(ToCsv(timers, now));
                return 0;

            case ListOutputType.Json:
                output.Write(ToJson(timers, now));
                return 0;

            case ListOutputType.Custom:
                foreach (var timer in timers)
                    output.WriteLine(TimerFormatter.Format(timer, customFormat!, string.Empty, now));
                break;

            default:
                var nameWidth = timers.Select(t => t.Name.Length).DefaultIfEmpty().Max();
                var stateWidth = timers.Select(t => t.State.ToString().Length).DefaultIfEmpty().Max();
                foreach (var timer in timers)
                {
                    output.WriteLine(
                        $"{timer.Name.PadRight(nameWidth)}: {timer.State.ToString().PadRight(stateWidth)} - " +
                        TimerFormatter.FormatElapsed(timer.GetElapsed(now), TimerFormatter.DefaultElapsedFormat));
                }
                break;
        }

        if (timers.Count > 0)
            output.WriteLine();

        output.WriteLine($"Found: {timers.Count} stopwatches");

        return 0;
    }

    private static List<TimerEntry> Sort(TimerList timers, ListSortField sortBy, DateTimeOffset now)
    {
        IOrderedEnumerable<TimerEntry> sorted = sortBy switch
        {
            ListSortField.Start => timers.OrderBy(t => t.Started),
            ListSortField.State => timers.OrderBy(t => t.State.ToString(), StringComparer.Ordinal),
            ListSortField.Elapsed => timers.OrderBy(t => t.GetElapsed(now)),
            _ => timers.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase),
        };

        // Ties are in name order, so the list is the same each time
        return [.. sorted.ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private static string ToCsv(IEnumerable<TimerEntry> timers, DateTimeOffset now)
    {
        return Csv.Rows(
        [
            ["Name", "Started", "State", "ElapsedSeconds"],
            .. timers.Select(t => new[]
            {
                t.Name,
                t.Started.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                t.State.ToString(),
                ((long)t.GetElapsed(now).TotalSeconds).ToString(CultureInfo.InvariantCulture),
            }),
        ]);
    }

    private static string ToJson(IEnumerable<TimerEntry> timers, DateTimeOffset now)
    {
        var items = timers.Select(t => new Dictionary<string, object>
        {
            ["name"] = t.Name,
            ["started"] = t.Started.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            ["state"] = t.State.ToString(),
            ["elapsedSeconds"] = (long)t.GetElapsed(now).TotalSeconds,
        });

        var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        return JsonSerializer.Serialize(items, options) + Environment.NewLine;
    }
}
