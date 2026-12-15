using System.Diagnostics;
using System.Globalization;
using System.Reflection.PortableExecutable;
using ExeInfo.Commands;
using PeNet;
using PeNet.Header.Pe;
using PeNet.Header.Resource;

namespace ExeInfo.Services;

/// <summary>
/// A Windows executable or DLL, and what can be read from it. <see cref="InfoType.Basic"/> comes from
/// <see cref="PEReader"/> and <see cref="FileVersionInfo"/>; the rest use PeNet.
/// </summary>
public sealed class ExeFile
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private readonly FileInfo _file;
    private readonly PeFile _pe;

    private ExeFile(FileInfo file, PeFile pe)
    {
        _file = file;
        _pe = pe;
    }

    /// <exception cref="BadImageFormatException">The file isn't a Portable Executable.</exception>
    public static ExeFile Open(string path)
    {
        var file = new FileInfo(path);

        // PEReader is strict about what a PE file is, so use it to reject anything else before PeNet reads it
        using (var stream = file.OpenRead())
        using (var reader = new PEReader(stream))
        {
            if (reader.PEHeaders.PEHeader is null)
                throw new BadImageFormatException("The file has no PE header (it may be an object file)");
        }

        return new ExeFile(file, new PeFile(file.FullName));
    }

    public IReadOnlyList<InfoTable> GetTables(InfoType type)
    {
        return type switch
        {
            InfoType.Basic => [GetBasic()],
            InfoType.Sections => [GetSections()],
            InfoType.Imports => [GetImports()],
            InfoType.Exports => [GetExports()],
            InfoType.Hashes => [GetHashes()],
            InfoType.Resources => GetResources(),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported info type")
        };
    }

    #region Basic

    private InfoTable GetBasic()
    {
        using var stream = _file.OpenRead();
        using var reader = new PEReader(stream);

        var headers = reader.PEHeaders;
        var coff = headers.CoffHeader;
        var pe = headers.PEHeader!;

        var debugEntries = reader.ReadDebugDirectory();
        var isReproducible = debugEntries.Any(e => e.Type == DebugDirectoryEntryType.Reproducible);

        var rows = new List<(string, string)>
        {
            ("File", _file.Name),
            ("Size", $"{_file.Length.ToString("N0", Invariant)} bytes"),
            ("Type", headers.IsDll ? "DLL" : headers.IsExe ? "Executable" : "Other"),
            ("Format", pe.Magic == PEMagic.PE32Plus ? "PE32+ (64-bit)" : "PE32 (32-bit)"),
            ("Machine", coff.Machine.ToString()),
            ("Subsystem", pe.Subsystem.ToString()),
            ("Compiled", FormatTimestamp(coff.TimeDateStamp, isReproducible)),
            ("Characteristics", coff.Characteristics.ToString()),
            ("DLL characteristics", pe.DllCharacteristics.ToString()),
            ("Entry point", $"0x{pe.AddressOfEntryPoint:X8}"),
            ("Image base", $"0x{pe.ImageBase:X}"),
            ("Size of image", $"{pe.SizeOfImage.ToString("N0", Invariant)} bytes"),
            ("Linker version", $"{pe.MajorLinkerVersion}.{pe.MinorLinkerVersion}"),
            ("OS version", $"{pe.MajorOperatingSystemVersion}.{pe.MinorOperatingSystemVersion}"),
            ("Subsystem version", $"{pe.MajorSubsystemVersion}.{pe.MinorSubsystemVersion}"),
            ("Checksum", $"0x{pe.CheckSum:X8}"),
        };

        if (headers.CorHeader is { } cor)
            rows.Add((".NET", $"Yes (runtime {cor.MajorRuntimeVersion}.{cor.MinorRuntimeVersion}, {cor.Flags})"));
        else
            rows.Add((".NET", "No"));

        rows.Add(("Reproducible build", isReproducible ? "Yes" : "No"));

        foreach (var entry in debugEntries.Where(e => e.Type == DebugDirectoryEntryType.CodeView))
        {
            var codeView = reader.ReadCodeViewDebugDirectoryData(entry);
            rows.Add(("PDB", codeView.Path));
            rows.Add(("PDB id", $"{codeView.Guid} (age {codeView.Age})"));
        }

        AddVersionDetails(rows, FileVersionInfo.GetVersionInfo(_file.FullName));

        return InfoTable.PropertyValue("Basic", rows);
    }

    private InfoTable GetSections()
    {
        using var stream = _file.OpenRead();
        using var reader = new PEReader(stream);

        return new InfoTable(
            "Sections",
            ["Name", "Virtual address", "Virtual size", "Raw size", "Characteristics"],
            reader.PEHeaders.SectionHeaders
                .Select(s => (IReadOnlyList<string>)
                [
                    s.Name,
                    $"0x{s.VirtualAddress:X8}",
                    s.VirtualSize.ToString("N0", Invariant),
                    s.SizeOfRawData.ToString("N0", Invariant),
                    s.SectionCharacteristics.ToString()
                ])
                .ToList(),
            [1, 2, 3]);
    }

    private static string FormatTimestamp(int timeDateStamp, bool isReproducible)
    {
        // A reproducible build doesn't put the time in the header - it holds a hash, which is meaningless as a date
        if (isReproducible)
            return $"Not recorded (reproducible build, header value 0x{timeDateStamp:X8})";

        if (timeDateStamp == 0)
            return "Not recorded";

        return DateTimeOffset.FromUnixTimeSeconds((uint)timeDateStamp).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", Invariant);
    }

    private static void AddVersionDetails(List<(string, string)> rows, FileVersionInfo info)
    {
        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                rows.Add((name, value));
        }

        Add("File version", info.FileVersion);
        Add("Product version", info.ProductVersion);
        Add("Product name", info.ProductName);
        Add("Company", info.CompanyName);
        Add("Description", info.FileDescription);
        Add("Copyright", info.LegalCopyright);
        Add("Original file name", info.OriginalFilename);
    }

    #endregion

    #region Imports and exports

    private InfoTable GetImports()
    {
        var rows = new List<IReadOnlyList<string>>();

        foreach (var import in _pe.ImportedFunctions ?? [])
            rows.Add([import.DLL ?? string.Empty, FormatImportName(import), import.Hint.ToString(Invariant)]);

        foreach (var import in _pe.DelayImportedFunctions ?? [])
            rows.Add([$"{import.DLL} (delay load)", FormatImportName(import), import.Hint.ToString(Invariant)]);

        return new InfoTable("Imports", ["DLL", "Function", "Hint"], rows, [2]);
    }

    // An import by ordinal has no name - the "hint" is its ordinal
    private static string FormatImportName(ImportFunction import)
        => string.IsNullOrEmpty(import.Name) ? $"#{import.Hint}" : import.Name;

    private InfoTable GetExports()
    {
        var rows = (_pe.ExportedFunctions ?? [])
            .Select(e => (IReadOnlyList<string>)
            [
                e.Ordinal.ToString(Invariant),
                e.Name ?? "(by ordinal only)",
                $"0x{e.Address:X8}",
                e.HasForward ? e.ForwardName ?? string.Empty : string.Empty
            ])
            .ToList();

        return new InfoTable("Exports", ["Ordinal", "Name", "Address", "Forwarded to"], rows, [0]);
    }

    #endregion

    #region Hashes

    private InfoTable GetHashes()
    {
        var rows = new List<(string, string)>
        {
            ("MD5", _pe.Md5 ?? string.Empty),
            ("SHA-1", _pe.Sha1 ?? string.Empty),
            ("SHA-256", _pe.Sha256 ?? string.Empty),
        };

        // Only files that import something have an import hash, and only .NET assemblies have a type reference hash
        if (!string.IsNullOrEmpty(_pe.ImpHash))
            rows.Add(("Import hash (ImpHash)", _pe.ImpHash));

        if (_pe.IsDotNet && !string.IsNullOrEmpty(_pe.TypeRefHash))
            rows.Add(("Type reference hash (TypeRefHash)", _pe.TypeRefHash));

        return InfoTable.PropertyValue("Hashes", rows, "Algorithm");
    }

    #endregion

    #region Resources

    private IReadOnlyList<InfoTable> GetResources()
    {
        var tables = new List<InfoTable>();

        if (_pe.Resources?.VsVersionInfo is { } versionInfo)
            tables.Add(GetVersionInformation(versionInfo));

        tables.Add(GetResourceEntries());

        return tables;
    }

    private static InfoTable GetVersionInformation(VsVersionInfo versionInfo)
    {
        var rows = new List<(string, string)>();

        if (versionInfo.VsFixedFileInfo is { } fixedInfo)
        {
            rows.Add(("File version (fixed)", FormatVersion(fixedInfo.DwFileVersionMS, fixedInfo.DwFileVersionLS)));
            rows.Add(("Product version (fixed)", FormatVersion(fixedInfo.DwProductVersionMS, fixedInfo.DwProductVersionLS)));
        }

        foreach (var table in versionInfo.StringFileInfo?.StringTable ?? [])
        {
            foreach (var value in table.String ?? [])
                rows.Add((value.SzKey ?? string.Empty, value.Value ?? string.Empty));
        }

        return InfoTable.PropertyValue("Version information", rows);
    }

    private static string FormatVersion(uint ms, uint ls) => $"{ms >> 16}.{ms & 0xFFFF}.{ls >> 16}.{ls & 0xFFFF}";

    private InfoTable GetResourceEntries()
    {
        var rows = new List<IReadOnlyList<string>>();

        if (_pe.ImageResourceDirectory is { } root)
            WalkResources(root, [], rows);

        return new InfoTable("Resources", ["Type", "Name", "Language", "Size", "Code page"], rows, [3, 4]);
    }

    /// <summary>Resources are a tree - type, then name, then language - with the data at the leaves.</summary>
    private static void WalkResources(ImageResourceDirectory directory, List<ImageResourceDirectoryEntry> path, List<IReadOnlyList<string>> rows)
    {
        foreach (var entry in directory.DirectoryEntries ?? [])
        {
            if (entry is null)
                continue;

            var entryPath = new List<ImageResourceDirectoryEntry>(path) { entry };

            if (entry.DataIsDirectory && entry.ResourceDirectory is { } subDirectory)
            {
                WalkResources(subDirectory, entryPath, rows);
                continue;
            }

            if (entry.ResourceDataEntry is not { } data)
                continue;

            rows.Add(
            [
                FormatResourceType(entryPath[0]),
                entryPath.Count > 1 ? FormatResourceName(entryPath[1]) : string.Empty,
                entryPath.Count > 2 ? $"0x{entryPath[2].ID:X4}" : string.Empty,
                data.Size1.ToString("N0", Invariant),
                data.CodePage.ToString(Invariant)
            ]);
        }
    }

    private static string FormatResourceName(ImageResourceDirectoryEntry entry)
        => entry.IsNamedEntry && !string.IsNullOrEmpty(entry.NameResolved) ? entry.NameResolved : entry.ID.ToString(Invariant);

    private static string FormatResourceType(ImageResourceDirectoryEntry entry)
    {
        if (entry.IsNamedEntry && !string.IsNullOrEmpty(entry.NameResolved))
            return entry.NameResolved;

        return entry.ID switch
        {
            1 => "Cursor",
            2 => "Bitmap",
            3 => "Icon",
            4 => "Menu",
            5 => "Dialog",
            6 => "String table",
            7 => "Font directory",
            8 => "Font",
            9 => "Accelerators",
            10 => "RCDATA",
            11 => "Message table",
            12 => "Cursor group",
            14 => "Icon group",
            16 => "Version",
            17 => "Dialog include",
            19 => "Plug and play",
            20 => "VXD",
            21 => "Animated cursor",
            22 => "Animated icon",
            23 => "HTML",
            24 => "Manifest",
            _ => $"#{entry.ID}"
        };
    }

    #endregion
}
