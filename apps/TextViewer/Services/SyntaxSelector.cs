using Terminal.Gui.Editor.Highlighting;

namespace TextViewer.Services;

/// <summary>Chooses the syntax highlighting for a file : none, by its extension, or a language by name (from those the Editor has built in).</summary>
internal static class SyntaxSelector
{
    public const string None = "None";
    public const string Auto = "Auto";

    /// <summary>The languages that can be named</summary>
    public static IReadOnlyList<string> Languages =>
        HighlightingManager.Instance.HighlightingDefinitions.Select(d => d.Name).Order(StringComparer.OrdinalIgnoreCase).ToList();

    public static bool IsValid(string? value) =>
        value is not null && (IsNone(value) || IsAuto(value) || FindByName(value) is not null);

    public static bool IsNone(string? value) => string.IsNullOrWhiteSpace(value) || string.Equals(value, None, StringComparison.OrdinalIgnoreCase);

    public static bool IsAuto(string? value) => string.Equals(value, Auto, StringComparison.OrdinalIgnoreCase);

    /// <summary>The definition for the option's value - null for None, or when Auto finds nothing for the file's extension</summary>
    public static IHighlightingDefinition? Resolve(string? value, string path)
    {
        if (IsNone(value))
            return null;

        return IsAuto(value)
            ? HighlightingManager.Instance.GetDefinitionByExtension(Path.GetExtension(path))
            : FindByName(value!);
    }

    private static IHighlightingDefinition? FindByName(string name) =>
        HighlightingManager.Instance.HighlightingDefinitions.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));
}
