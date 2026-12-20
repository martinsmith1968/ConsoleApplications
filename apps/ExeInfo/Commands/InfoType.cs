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
    Resources,

    /// <summary>The Authenticode signature: the embedded one, and whether the file is signed by a catalog.</summary>
    Signature,

    /// <summary>The details of a .NET assembly: its name, target framework, strong name and the assemblies it references.</summary>
    DotNet
}
