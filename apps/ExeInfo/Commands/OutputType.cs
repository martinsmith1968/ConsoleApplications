namespace ExeInfo.Commands;

public enum OutputType
{
    /// <summary>Tables, for reading on screen.</summary>
    Display = 1,

    /// <summary>CSV, for use in other tools.</summary>
    Csv,

    /// <summary>JSON, for use in other tools.</summary>
    Json,

    /// <summary>XML, for use in other tools.</summary>
    Xml
}
