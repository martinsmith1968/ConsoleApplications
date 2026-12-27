using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Services;
using DotMake.CommandLine;
using DotMake.CommandLine.Spike.Common;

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

/// <remarks>
/// Without an explicit Name this came out as "List": DotMake drops the "Command" suffix but then applies the
/// command's NameCasingConvention, which is PascalCase here because that is what the options need.
/// </remarks>
[CliCommand(Name = "list", Description = "List all the Stopwatches")]
[CliExamples(
    "",
    "-s Elapsed -r",
    "-o Csv",
    "-o Custom --fmt {name} started %H:%M")]
public class ListCommand : TimerSettings
{
    [CliOption(Aliases = ["-o"], Description = "How to show the list: for reading, as CSV or JSON for other tools, or with your own format")]
    public ListOutputType OutputType { get; set; } = ListOutputType.Display;

    [CliOption(Aliases = ["--fmt"], Required = false, Description = "The format for each Stopwatch, for -o Custom - with {name}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
    public string? CustomFormat { get; set; }

    [CliOption(Aliases = ["-s"], Description = "The field to put the Stopwatches in order by")]
    public ListSortField SortBy { get; set; } = ListSortField.Name;

    [CliOption(Aliases = ["-r"], Description = "Put them in reverse order")]
    public bool SortReverse { get; set; }

    public int Run()
    {
        // The Spectre version does this in Settings.Validate(), which runs before the command does
        if (OutputType == ListOutputType.Custom && string.IsNullOrWhiteSpace(CustomFormat))
        {
            Console.Error.WriteLine($"ERROR: {nameof(CustomFormat)} is required for the output type {ListOutputType.Custom}");
            return 1;
        }

        var store = Store;
        if (VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();
        var timers = Sort(store.Read(), SortBy, now);
        if (SortReverse)
            timers.Reverse();

        switch (OutputType)
        {
            case ListOutputType.Csv:
                Console.Out.Write(ToCsv(timers, now));
                return 0;

            case ListOutputType.Json:
                Console.Out.Write(ToJson(timers, now));
                return 0;

            case ListOutputType.Custom:
                foreach (var timer in timers)
                    Console.Out.WriteLine(TimerFormatter.Format(timer, CustomFormat!, string.Empty, now));
                break;

            default:
                var nameWidth = timers.Select(t => t.Name.Length).DefaultIfEmpty().Max();
                var stateWidth = timers.Select(t => t.State.ToString().Length).DefaultIfEmpty().Max();
                foreach (var timer in timers)
                {
                    Console.Out.WriteLine(
                        $"{timer.Name.PadRight(nameWidth)}: {timer.State.ToString().PadRight(stateWidth)} - " +
                        TimerFormatter.FormatElapsed(timer.GetElapsed(now), TimerFormatter.DefaultElapsedFormat));
                }
                break;
        }

        if (timers.Count > 0)
            Console.Out.WriteLine();

        Console.Out.WriteLine($"Found: {timers.Count} stopwatches");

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
