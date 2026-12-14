namespace ConsoleApplications.Common.Attributes;

/// <summary>
/// Marks an alternative spelling an enum member can also be given as on the command line, e.g. the American
/// "Center" for <c>Centre</c>. <see cref="Converters.AlternateSpellingEnumConverter{TEnum}"/> accepts it and the
/// help lists it next to the member.
/// </summary>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
public sealed class AlternateSpellingAttribute(string spelling) : Attribute
{
    public string Spelling { get; } = spelling;
}
