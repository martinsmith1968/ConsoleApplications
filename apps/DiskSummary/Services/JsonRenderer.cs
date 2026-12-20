using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DiskSummary.Services;

/// <summary>
/// Writes the folder summaries as a JSON array, an object for each folder. Sizes are byte counts and dates ISO 8601
/// (<c>yyyy-MM-ddTHH:mm:ss</c>, or null if there is none).
/// </summary>
public static class JsonRenderer
{
    public const string DateFormat = "s";

    public static string ToJson(IEnumerable<FolderSummary> folders, bool includeSizeOnDisk)
    {
        var items = folders.Select(f =>
        {
            var item = new Dictionary<string, object?>
            {
                ["name"] = f.Name,
                ["totalBytes"] = f.TotalBytes,
            };
            if (includeSizeOnDisk)
                item["sizeOnDiskBytes"] = f.SizeOnDiskBytes;
            item["created"] = Format(f.CreatedDate);
            item["latestFileModified"] = Format(f.LatestFileModifiedDate);

            return item;
        });

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // it is data, not HTML - keep the names readable
        };

        return JsonSerializer.Serialize(items, options) + Environment.NewLine;
    }

    private static string? Format(DateTime? date) => date?.ToString(DateFormat, CultureInfo.InvariantCulture);
}
