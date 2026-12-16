using System.ComponentModel;
using BackgroundTimer.Services;
using ConsoleApplications.Common.Interfaces;
using ConsoleApplications.Common.Services;
using Spectre.Console;
using Spectre.Console.Cli;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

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

[Description("List all the Stopwatches")]
public sealed class ListCommand : Command<ListCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => "list";

    public sealed class Settings : TimerSettings
    {
        [Description("How to show the list: for reading, as CSV or JSON for other tools, or with your own format")]
        [CommandOption("-o|--OutputType", isRequired: false)]
        [DefaultValue(ListOutputType.Display)]
        public ListOutputType OutputType { get; set; } = ListOutputType.Display;

        [Description("The format for each Stopwatch, for -o Custom - with {name}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d %H:%M:%S style codes")]
        [CommandOption("--fmt|--CustomFormat", isRequired: false)]
        public string? CustomFormat { get; set; }

        [Description("The field to put the Stopwatches in order by")]
        [CommandOption("-s|--SortBy", isRequired: false)]
        [DefaultValue(ListSortField.Name)]
        public ListSortField SortBy { get; set; } = ListSortField.Name;

        [Description("Put them in reverse order")]
        [CommandOption("-r|--SortReverse", isRequired: false)]
        [DefaultValue(false)]
        public bool SortReverse { get; set; }

        public override ValidationResult Validate()
        {
            return OutputType == ListOutputType.Custom && string.IsNullOrWhiteSpace(CustomFormat)
                ? ValidationResult.Error($"{nameof(CustomFormat)} is required for the output type {ListOutputType.Custom}")
                : base.Validate();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "list" ] },
            { [ "list", "-s", "Elapsed", "-r" ] },
            { [ "list", "-o", "Csv" ] },
            { [ "list", "-o", "Custom", "--fmt", "{name} started %H:%M" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var store = settings.Store;
        if (settings.VerboseOutput)
            TimerOutput.ShowDataFile(store);

        var now = Clock.Now();
        var timers = Sort(store.Read(), settings.SortBy, now);
        if (settings.SortReverse)
            timers.Reverse();

        switch (settings.OutputType)
        {
            case ListOutputType.Csv:
                Console.Out.Write(ToCsv(timers, now));
                return 0;

            case ListOutputType.Json:
                Console.Out.Write(ToJson(timers, now));
                return 0;

            case ListOutputType.Custom:
                foreach (var timer in timers)
                    Console.Out.WriteLine(TimerFormatter.Format(timer, settings.CustomFormat!, string.Empty, now));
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
