using System.Text.Encodings.Web;
using System.Text.Json;

namespace IniFileHandler.Services;

public static class JsonExporter
{
    /// <summary>
    /// Builds JSON text: an object for each section (the global keys, found before any section, under an empty name),
    /// holding its keys and values - all strings, as an INI file has no types. A key repeated in a section keeps its last value.
    /// </summary>
    public static string ToJson(IEnumerable<IniEntry> entries)
    {
        var sections = new Dictionary<string, Dictionary<string, string>>();

        foreach (var entry in entries)
        {
            if (!sections.TryGetValue(entry.Section, out var keys))
                sections[entry.Section] = keys = new Dictionary<string, string>();

            keys[entry.Key] = entry.Value;
        }

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // it is data, not HTML - keep the values readable
        };

        return JsonSerializer.Serialize(sections, options) + Environment.NewLine;
    }
}
