using System.Text;

namespace TextViewer.Services;

/// <summary>Chooses how the bytes of a file (or what is piped in) are read as text : Auto, or an encoding by name or code page number.</summary>
internal static class EncodingSelector
{
    /// <summary>Go by the byte order mark, and read it as UTF-8 if there isn't one - what <see cref="File.ReadAllText(string)"/> does</summary>
    public const string Auto = "Auto";

    static EncodingSelector()
    {
        // .NET only knows the Unicode encodings and ASCII until this is done - not windows-1252, or the DOS code pages
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>
    /// Reads "Auto" (or nothing) as <paramref name="encoding"/> null - which is valid - and otherwise an encoding by name (utf-8, utf-16,
    /// windows-1252, iso-8859-1, ascii, ...) or code page number (1252). Anything else isn't an encoding.
    /// </summary>
    public static bool TryParse(string? value, out Encoding? encoding)
    {
        encoding = null;

        if (string.IsNullOrWhiteSpace(value) || string.Equals(value.Trim(), Auto, StringComparison.OrdinalIgnoreCase))
            return true;

        try
        {
            encoding = int.TryParse(value.Trim(), out var codePage) ? Encoding.GetEncoding(codePage) : Encoding.GetEncoding(value.Trim());
            return true;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    public static bool IsValid(string? value) => TryParse(value, out _);

    /// <summary>What to show for an encoding : its standard name (utf-8, windows-1252)</summary>
    public static string Describe(Encoding? encoding) => encoding?.WebName ?? Auto;
}