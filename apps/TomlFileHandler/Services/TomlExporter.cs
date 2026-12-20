using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Tommy;

namespace TomlFileHandler.Services;

/// <summary>Converts a TOML document to other formats.</summary>
public static class TomlExporter
{
    /// <summary>
    /// JSON, indented. Tables are objects, arrays are arrays, and the TOML types that JSON doesn't have (dates and times) are
    /// written as strings in their TOML form.
    /// </summary>
    public static string ToJson(TomlTable table)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // it is data, not HTML - keep the values readable
        };

        return JsonSerializer.Serialize(ToObject(table), options) + Environment.NewLine;
    }

    /// <summary>
    /// INI: the top level values first, then a <c>[section]</c> for each table (a table inside a table is <c>[outer.inner]</c>).
    /// INI has no arrays, so an array is written as <c>key[0]=</c>, <c>key[1]=</c> ... , and an array of tables as the
    /// sections <c>[name[0]]</c>, <c>[name[1]]</c> ... . A value with a line break has it written as <c>\n</c>, so each
    /// entry stays on one line.
    /// </summary>
    public static string ToIni(TomlTable table)
    {
        var ini = new StringBuilder();
        var first = true;

        WriteSection(ini, null, table, ref first);

        return ini.ToString();
    }

    private static object? ToObject(TomlNode node)
    {
        if (node is TomlTable table)
            return table.RawTable.ToDictionary(pair => pair.Key, pair => ToObject(pair.Value));

        if (node is TomlArray array)
            return array.Children.Select(ToObject).ToList();

        if (node.IsString)
            return node.AsString.Value;
        if (node.IsInteger)
            return node.AsInteger.Value;
        if (node.IsBoolean)
            return node.AsBoolean.Value;
        if (node.IsFloat)
        {
            var value = node.AsFloat.Value;

            // JSON has no NaN or infinity, so they are written as text, as TOML does (nan, inf, -inf)
            return double.IsFinite(value) ? value : node.ToInlineToml();
        }

        return node.ToInlineToml();
    }

    private static void WriteSection(StringBuilder ini, string? name, TomlTable table, ref bool first)
    {
        // A section's own entries: simple values, and arrays of simple values
        var entries = new List<string>();

        foreach (var (key, node) in table.RawTable)
        {
            if (node is TomlTable || IsArrayOfTables(node))
                continue;

            if (node is TomlArray array)
            {
                for (var i = 0; i < array.ChildrenCount; i++)
                    entries.Add($"{key}[{i}]={Value(array[i])}");
            }
            else
            {
                entries.Add($"{key}={Value(node)}");
            }
        }

        // The top level only gets a block if it has something in it, but a [section] is always written (even if empty)
        if (name is not null || entries.Count > 0)
        {
            if (!first)
                ini.AppendLine();

            first = false;

            if (name is not null)
                ini.AppendLine($"[{name}]");

            foreach (var entry in entries)
                ini.AppendLine(entry);
        }

        foreach (var (key, node) in table.RawTable)
        {
            var path = name is null ? key : $"{name}.{key}";

            if (node is TomlTable child)
            {
                WriteSection(ini, path, child, ref first);
            }
            else if (IsArrayOfTables(node))
            {
                var items = node.AsArray;
                for (var i = 0; i < items.ChildrenCount; i++)
                    WriteSection(ini, $"{path}[{i}]", items[i].AsTable, ref first);
            }
        }
    }

    /// <summary>An array whose elements are all tables - written as sections of their own rather than as values.</summary>
    private static bool IsArrayOfTables(TomlNode node) => node is TomlArray { ChildrenCount: > 0 } array && array.Children.All(c => c is TomlTable);

    private static string Value(TomlNode node)
    {
        var text = node switch
        {
            TomlString s => s.Value,
            TomlFloat f when double.IsFinite(f.Value) => f.Value.ToString("R", CultureInfo.InvariantCulture),
            TomlBoolean b => b.Value ? "true" : "false",
            TomlInteger i => i.Value.ToString(CultureInfo.InvariantCulture),
            _ => node.ToInlineToml(),   // dates and times, infinity and NaN, and a nested array or table: in their TOML form
        };

        return text.Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");
    }
}
