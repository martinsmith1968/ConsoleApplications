namespace TextViewer.Services;

internal static class LinePosition
{
    /// <summary>
    /// Reads "line" or "line:column" (a comma works as well as the colon), both counting from 1. Anything else - no number, a number below 1 -
    /// is not a position. A missing column is column 1.
    /// </summary>
    public static bool TryParse(string? text, out int line, out int column)
    {
        line = 0;
        column = 1;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        var parts = text.Split([':', ','], StringSplitOptions.None);
        if (parts.Length > 2)
            return false;

        if (!int.TryParse(parts[0].Trim(), out line) || line < 1)
            return false;

        if (parts.Length == 2 && (!int.TryParse(parts[1].Trim(), out column) || column < 1))
            return false;

        return true;
    }
}
