using System.ComponentModel;
using System.Globalization;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using DiskSummary.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace DiskSummary.Commands;

[Description("Show the disk space occupied by each top level folder under a base folder")]
public sealed class SpaceCommand : Command<SpaceCommand.Settings>, ICustomCommand
{
    private const int HighlightCount = 3;
    private const string DateFormat = "yyyy-MM-dd HH:mm";

    public static string GetCommandName() => "space";

    public sealed class Settings : CommonCommandSettings
    {
        [Description("The base folder to scan")]
        [CommandArgument(0, "<folder>")]
        public string Folder { get; set; } = string.Empty;

        [Description("The output style")]
        [CommandOption($"-s|--{nameof(Style)}", isRequired: false)]
        [DefaultValue(SummaryStyle.Table)]
        public SummaryStyle Style { get; set; }

        [Description("The property to order the results by")]
        [CommandOption($"-o|--{nameof(OrderBy)}", isRequired: false)]
        [DefaultValue(SummaryOrderBy.Name)]
        public SummaryOrderBy OrderBy { get; set; }

        [Description("Order the results descending")]
        [CommandOption($"-d|--{nameof(OrderByDescending)}", isRequired: false)]
        [DefaultValue(false)]
        public bool OrderByDescending { get; set; }

        [Description("Show a totals row (true/false)")]
        [CommandOption("--totals-row <SHOW>", isRequired: false)]
        [DefaultValue(true)]
        public bool TotalsRow { get; set; } = true;

        public void CustomValidate()
        {
            if (!Directory.Exists(Folder))
                throw new DirectoryNotFoundException($"Folder not found: {Folder}");
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ GetCommandName(), @"C:\Dev", "-o", "TotalSize", "-d" ] },
        };
    }

    public override ValidationResult Validate(CommandContext context, Settings settings)
    {
        try
        {
            settings.CustomValidate();

            return base.Validate(context, settings);
        }
        catch (Exception ex)
        {
            return ValidationResult.Error(ex.Message);
        }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var scan = FolderScanner.Scan(new DirectoryInfo(settings.Folder));

        var folders = Order(scan.Folders, settings.OrderBy, settings.OrderByDescending);

        switch (settings.Style)
        {
            case SummaryStyle.Breakdown:
                WriteBreakdown(folders, settings);
                break;
            case SummaryStyle.Barchart:
                WriteBarChart(folders, settings);
                break;
            default:
                WriteTable(folders, settings);
                break;
        }

        if (scan.SkippedCount > 0)
            CommonCommandApp.DisplayError($"{scan.SkippedCount} item(s) skipped (inaccessible or reparse points)");

        return 0;
    }

    internal static IReadOnlyList<FolderSummary> Order(IEnumerable<FolderSummary> folders, SummaryOrderBy orderBy, bool descending)
    {
        return (orderBy, descending) switch
        {
            (SummaryOrderBy.TotalSize, false) => folders.OrderBy(f => f.TotalBytes).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            (SummaryOrderBy.TotalSize, true) => folders.OrderByDescending(f => f.TotalBytes).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            (_, false) => folders.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => folders.OrderByDescending(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList(),
        };
    }

    private static readonly Color[] ChartColors =
    [
        Color.Red, Color.Orange1, Color.Yellow, Color.Green, Color.Aqua, Color.Blue,
        Color.Purple, Color.Fuchsia, Color.Grey, Color.Teal, Color.Olive, Color.Maroon,
    ];

    private static void WriteBreakdown(IReadOnlyList<FolderSummary> folders, Settings settings)
    {
        var chart = new BreakdownChart()
            .Width(Math.Max(20, Math.Min(AnsiConsole.Profile.Width, 120)))
            .ShowTags()
            .ShowTagValues()
            .UseValueFormatter(v => FormatSize((long)v));

        var sized = folders.Where(f => f.TotalBytes > 0).ToList();

        for (var i = 0; i < sized.Count; i++)
            chart.AddItem(Markup.Escape(sized[i].Name), sized[i].TotalBytes, ChartColors[i % ChartColors.Length]);

        AnsiConsole.Write(chart);

        if (settings.TotalsRow)
            AnsiConsole.MarkupLine($"[bold]Total:[/] {FormatSize(folders.Sum(f => f.TotalBytes))}");
    }

    private static void WriteBarChart(IReadOnlyList<FolderSummary> folders, Settings settings)
    {
        var chart = new BarChart()
            .Width(Math.Max(20, Math.Min(AnsiConsole.Profile.Width, 120)))
            .UseValueFormatter(v => FormatSize((long)v));

        var sized = folders.Where(f => f.TotalBytes > 0).ToList();

        for (var i = 0; i < sized.Count; i++)
            chart.AddItem(Markup.Escape(sized[i].Name), sized[i].TotalBytes, ChartColors[i % ChartColors.Length]);

        AnsiConsole.Write(chart);

        if (settings.TotalsRow)
            AnsiConsole.MarkupLine($"[bold]Total:[/] {FormatSize(folders.Sum(f => f.TotalBytes))}");
    }

    private static void WriteTable(IReadOnlyList<FolderSummary> folders, Settings settings)
    {
        var table = new Table();
        table.AddColumn("Folder");
        table.AddColumn(new TableColumn("Total Space").RightAligned());
        table.AddColumn("Created");
        table.AddColumn("Latest File Modified");

        var largest = GetLargestFolders(folders, HighlightCount);

        foreach (var folder in folders)
        {
            var style = largest.Contains(folder) ? "red" : null;

            table.AddRow(
                Highlight(Markup.Escape(folder.Name), style),
                Highlight(FormatSize(folder.TotalBytes), style),
                Highlight(FormatDate(folder.CreatedDate), style),
                Highlight(FormatDate(folder.LatestFileModifiedDate), style));
        }

        if (settings.TotalsRow)
        {
            var latest = folders.Max(f => f.LatestFileModifiedDate);

            table.AddEmptyRow();
            table.AddRow("[bold]Total[/]", FormatSize(folders.Sum(f => f.TotalBytes)), string.Empty, FormatDate(latest));
        }

        AnsiConsole.Write(table);
    }

    /// <summary>The largest real folders by size (the "(files)" entry and empty folders are never highlighted).</summary>
    internal static HashSet<FolderSummary> GetLargestFolders(IEnumerable<FolderSummary> folders, int count)
        => folders
            .Where(f => f.Name != FolderScanner.LooseFilesName && f.TotalBytes > 0)
            .OrderByDescending(f => f.TotalBytes)
            .Take(count)
            .ToHashSet();

    private static string Highlight(string text, string? style)
        => style is null || text.Length == 0 ? text : $"[{style}]{text}[/]";

    internal static string FormatSize(long bytes)
    {
        var ci = CultureInfo.InvariantCulture;

        return bytes switch
        {
            >= 1L << 30 => string.Format(ci, "{0:N2} GB", (double)bytes / (1L << 30)),
            >= 1L << 20 => string.Format(ci, "{0:N2} MB", (double)bytes / (1L << 20)),
            _ => string.Format(ci, "{0:N2} KB", (double)bytes / (1L << 10)),
        };
    }

    private static string FormatDate(DateTime? date)
        => date?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? string.Empty;
}
