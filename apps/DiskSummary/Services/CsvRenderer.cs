using System.Globalization;
using ConsoleApplications.Common.Services;

namespace DiskSummary.Services;

/// <summary>
/// Writes the folder summaries as CSV: a header row, then a row for each folder. Sizes are written as plain byte counts
/// (not "1.50 MB") and dates in a sortable form, so the file can be used in other tools without parsing.
/// </summary>
public static class CsvRenderer
{
    public const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    public static string ToCsv(IEnumerable<FolderSummary> folders, bool includeSizeOnDisk, string? newLine = null)
    {
        var header = new List<string> { "Folder", "TotalBytes" };
        if (includeSizeOnDisk)
            header.Add("SizeOnDiskBytes");
        header.Add("Created");
        header.Add("LatestFileModified");

        var rows = new List<IEnumerable<string?>> { header };

        foreach (var folder in folders)
        {
            var row = new List<string> { folder.Name, folder.TotalBytes.ToString(CultureInfo.InvariantCulture) };
            if (includeSizeOnDisk)
                row.Add(folder.SizeOnDiskBytes.ToString(CultureInfo.InvariantCulture));
            row.Add(FormatDate(folder.CreatedDate));
            row.Add(FormatDate(folder.LatestFileModifiedDate));

            rows.Add(row);
        }

        return Csv.Rows(rows, newLine);
    }

    private static string FormatDate(DateTime? date)
        => date?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? string.Empty;
}
