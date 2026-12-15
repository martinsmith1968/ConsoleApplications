namespace ExeInfo.Commands;

public enum InfoType
{
    /// <summary>The headers and version details (read with PEReader and FileVersionInfo).</summary>
    Basic = 1,

    /// <summary>The sections of the file: their addresses, sizes and characteristics.</summary>
    Sections,

    /// <summary>The functions the file imports from other DLLs.</summary>
    Imports,

    /// <summary>The functions the file exports.</summary>
    Exports,

    /// <summary>The file's hashes, including the import hash.</summary>
    Hashes,

    /// <summary>The version information and the resources (icons, manifest etc.) in the file.</summary>
    Resources
}
