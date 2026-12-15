using Tommy;

namespace TomlFileHandler.Services;

public class TommyTOMLFileService
{
    public static TomlTable ReadFile(string fileName)
    {
        using var reader = File.OpenText(fileName);

        return TOML.Parse(reader);
    }

    public static TomlTable ReadText(string text)
    {
        using var reader = new StringReader(text);

        return TOML.Parse(reader);
    }

    public static void WriteFile(TomlTable table, string fullName)
    {
        using var writer = File.CreateText(fullName);

        table.WriteTo(writer);

        writer.Flush();
    }

    /// <summary>
    /// The node for a key (or for an element of its array, if there is a <paramref name="valueIndex"/> - a negative one counts back
    /// from the end), or null if the key (or its section, or that element) doesn't exist.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">There is an index but the key isn't an array.</exception>
    public static TomlNode? GetTomlNode(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var section = !string.IsNullOrWhiteSpace(sectionName)
            ? table[sectionName]
            : table;

        // Tommy returns a placeholder node for a key (or section) that isn't there, rather than null
        if (!section.HasKey(keyName))
            return null;

        var node = section[keyName];

        if (valueIndex.HasValue)
        {
            if (node is not TomlArray valueArray)
            {
                throw new ArgumentOutOfRangeException(keyName, valueIndex, $"Cannot access Index: {valueIndex} - '{keyName}' is not an array");
            }

            var arrayIndex = valueIndex.Value >= 0
                ? valueIndex.Value
                : valueArray.ChildrenCount + valueIndex.Value;

            if (arrayIndex < 0 || arrayIndex >= valueArray.ChildrenCount)
                return null;

            node = valueArray[arrayIndex];
        }

        return node;
    }

    public static string? GetTomlValue(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        return GetTomlNode(table, sectionName, keyName, valueIndex)
            ?.ToString();
    }

    public static int GetTomlValueAsInt(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var node = GetTomlNode(table, sectionName, keyName, valueIndex);

        if (!(node?.IsInteger) ?? false)
            throw new InvalidCastException($"Key: '{keyName}' is not an {nameof(Int32)}");

        return Convert.ToInt32(node!.AsInteger.Value);
    }

    public static long GetTomlValueAsLong(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var node = GetTomlNode(table, sectionName, keyName, valueIndex);

        if (!(node?.IsInteger) ?? false)
            throw new InvalidCastException($"Key: '{keyName}' is not an {nameof(Int64)}");

        return node!.AsInteger.Value;
    }

    public static bool GetTomlValueAsBool(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var node = GetTomlNode(table, sectionName, keyName, valueIndex);

        if (!(node?.IsBoolean) ?? false)
            throw new InvalidCastException($"Key: '{keyName}' is not an {nameof(Boolean)}");

        return node!.AsBoolean.Value;
    }

    public static double GetTomlValueAsFloat(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var node = GetTomlNode(table, sectionName, keyName, valueIndex);

        if (!(node?.IsFloat) ?? false)
            throw new InvalidCastException($"Key: '{keyName}' is not an {nameof(Double)}");

        return node!.AsFloat.Value;
    }

    public static DateTime GetTomlValueAsDateTime(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var node = GetTomlNode(table, sectionName, keyName, valueIndex);

        if (!(node?.IsDateTime) ?? false)
            throw new InvalidCastException($"Key: '{keyName}' is not an {nameof(DateTime)}");

        return node!.AsDateTimeLocal.Value;
    }

    public static DateTimeOffset GetTomlValueAsDateTimeOffset(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        var node = GetTomlNode(table, sectionName, keyName, valueIndex);

        if (!(node?.IsDateTime) ?? false)
            throw new InvalidCastException($"Key: '{keyName}' is not an {nameof(DateTime)}");

        return node!.AsDateTimeOffset.Value;
    }

    public static string KeyNotFoundMessage(string sectionName, string keyName, int? valueIndex = null)
    {
        var key = valueIndex.HasValue ? $"{keyName}[{valueIndex}]" : keyName;

        return string.IsNullOrWhiteSpace(sectionName) ? $"Key: {key} not found" : $"Key: {key} not found in section {sectionName}";
    }

    /// <summary>Whether the key (or the array element, if there is a <paramref name="valueIndex"/>) exists. A key that isn't an array has no elements.</summary>
    public static bool ValueExists(TomlTable table, string sectionName, string keyName, int? valueIndex = null)
    {
        try
        {
            return GetTomlNode(table, sectionName, keyName, valueIndex) is not null;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>Whether there is a section (a table) of that name - a plain value with the name isn't one.</summary>
    public static bool SectionExists(TomlTable table, string sectionName)
        => !string.IsNullOrWhiteSpace(sectionName) && table.HasKey(sectionName) && table[sectionName].IsTable;

    /// <summary>Deletes a key (from a section, or the top level if there is no section name). False if it (or its section) isn't there.</summary>
    public static bool DeleteKey(TomlTable table, string sectionName, string keyName)
    {
        // Tommy returns a placeholder node for a section that isn't there, rather than null
        if (!string.IsNullOrWhiteSpace(sectionName) && !table.HasKey(sectionName))
            return false;

        var container = string.IsNullOrWhiteSpace(sectionName) ? table : table[sectionName];

        if (!container.HasKey(keyName))
            return false;

        container.Delete(keyName);

        return true;
    }

    /// <summary>Deletes a whole section. False if it isn't there.</summary>
    public static bool DeleteSection(TomlTable table, string sectionName)
    {
        if (!table.HasKey(sectionName))
            return false;

        table.Delete(sectionName);

        return true;
    }

    public static void SetTomlValue(TomlTable table, string sectionName, string keyName, int? valueIndex, string value)
    {
        var container = string.IsNullOrWhiteSpace(sectionName)
            ? table
            : table[sectionName];

        if (!valueIndex.HasValue)
        {
            container[keyName] = value;
            return;
        }

        if (valueIndex.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(valueIndex), valueIndex, "Value must be zero or greater");

        var arrayNode = container[keyName];
        if (arrayNode is null || !arrayNode.IsArray)
        {
            arrayNode = new TomlArray();
            container[keyName] = arrayNode;
        }

        var array = arrayNode.AsArray;

        while (array.ChildrenCount <= valueIndex.Value)
            array.Add(null);

        array[valueIndex.Value] = value;
    }
}
