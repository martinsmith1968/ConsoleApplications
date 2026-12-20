using System.ComponentModel;
using System.Globalization;
using ConsoleApplications.Common.Attributes;

namespace ConsoleApplications.Common.Converters;

/// <summary>
/// Converts text to an enum, case-insensitively, also accepting any <see cref="AlternateSpellingAttribute"/> on its members.
/// An unrecognised value fails with a message listing the valid ones.
/// </summary>
public sealed class AlternateSpellingEnumConverter<TEnum> : TypeConverter
    where TEnum : struct, Enum
{
    private static readonly Dictionary<string, TEnum> Map = BuildMap();

    private static Dictionary<string, TEnum> BuildMap()
    {
        var map = new Dictionary<string, TEnum>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in typeof(TEnum).GetFields().Where(f => f.IsLiteral))
        {
            var value = (TEnum)field.GetValue(null)!;
            map[field.Name] = value;

            foreach (var alternate in field.GetCustomAttributes(typeof(AlternateSpellingAttribute), false).Cast<AlternateSpellingAttribute>())
                map[alternate.Spelling] = value;
        }

        return map;
    }

    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is not string text)
            return base.ConvertFrom(context, culture, value)!;

        if (Map.TryGetValue(text.Trim(), out var result))
            return result;

        var valid = Enum.GetNames<TEnum>().Where(n => n != "Unknown"); // in value order, as the help lists them

        throw new InvalidArgumentValueException($"'{text}' is not a valid {typeof(TEnum).Name}. Valid values are: {string.Join(", ", valid)}");
    }
}
