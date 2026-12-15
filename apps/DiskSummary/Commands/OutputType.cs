namespace DiskSummary.Commands;

public enum OutputType
{
    /// <summary>The table or chart chosen by the style, for reading on screen.</summary>
    Display = 1,

    /// <summary>CSV, for use in other tools.</summary>
    Csv,

    /// <summary>JSON, for use in other tools.</summary>
    Json,

    /// <summary>XML, for use in other tools.</summary>
    Xml
}
