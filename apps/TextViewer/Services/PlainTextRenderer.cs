using System.Text;

namespace TextViewer.Services;

/// <summary>Formats text for plain (non interactive) output : expands tabs, and optionally numbers the lines.</summary>
internal static class PlainTextRenderer
{
    public static void Write(TextWriter writer, IEnumerable<string> lines, bool lineNumbers, int tabWidth)
    {
        var all = lines as IReadOnlyList<string> ?? lines.ToList();
        var numberWidth = all.Count.ToString().Length;

        for (var i = 0; i < all.Count; i++)
        {
            if (lineNumbers)
                writer.Write($"{(i + 1).ToString().PadLeft(numberWidth)} | ");

            writer.WriteLine(ExpandTabs(all[i], tabWidth));
        }
    }

    /// <summary>Replaces tabs with spaces, up to the next tab stop</summary>
    public static string ExpandTabs(string line, int tabWidth)
    {
        if (!line.Contains('\t'))
            return line;

        var sb = new StringBuilder(line.Length + 16);
        foreach (var c in line)
        {
            if (c == '\t')
                sb.Append(' ', tabWidth - (sb.Length % tabWidth));
            else
                sb.Append(c);
        }

        return sb.ToString();
    }
}
