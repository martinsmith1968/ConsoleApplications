using ExeInfo.Commands;
using ExeInfo.Services;

namespace ExeInfo.Tests;

/// <summary>
/// The readers, tested directly - against the contents of Fixtures\sample.dll (see make_sample_pe.py).
/// </summary>
public sealed class ExeFileTests : IDisposable
{
    private static readonly string SampleDll = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample.dll");

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("ExeFileTests");

    public void Dispose() => _root.Delete(true);

    private static ExeFile Sample() => ExeFile.Open(SampleDll);

    private static IReadOnlyList<string> Column(InfoTable table, int index) => table.Rows.Select(r => r[index]).ToList();

    private static string Value(InfoTable table, string property) => table.Rows.Single(r => r[0] == property)[1];

    [Fact]
    public void Basic_is_a_properties_table_and_Sections_a_table_of_its_own()
    {
        Sample().GetTables(InfoType.Basic).Select(t => t.Title).ShouldBe(["Basic"]);
        Sample().GetTables(InfoType.Sections).Select(t => t.Title).ShouldBe(["Sections"]);
    }

    [Fact]
    public void Basic_describes_the_headers()
    {
        var basic = Sample().GetTables(InfoType.Basic)[0];

        Value(basic, "File").ShouldBe("sample.dll");
        Value(basic, "Type").ShouldBe("DLL");
        Value(basic, "Format").ShouldBe("PE32+ (64-bit)");
        Value(basic, "Machine").ShouldBe("Amd64");
        Value(basic, "Subsystem").ShouldBe("WindowsCui");
        Value(basic, "Compiled").ShouldBe("2020-09-13 12:26:40 UTC");
        Value(basic, "Entry point").ShouldBe("0x00001000");
        Value(basic, ".NET").ShouldBe("No");
        Value(basic, "Reproducible build").ShouldBe("No");
    }

    [Fact]
    public void Basic_includes_the_version_details()
    {
        var basic = Sample().GetTables(InfoType.Basic)[0];

        Value(basic, "File version").ShouldBe("1.2.3.4");
        Value(basic, "Company").ShouldBe("Example Co");
        Value(basic, "Product name").ShouldBe("ExeInfo test fixtures");
    }

    [Fact]
    public void Sections_lists_the_sections()
    {
        var sections = Sample().GetTables(InfoType.Sections).Single();

        Column(sections, 0).ShouldBe([".text", ".rdata", ".rsrc"]);
        Column(sections, 1).ShouldBe(["0x00001000", "0x00002000", "0x00003000"]);
    }

    [Fact]
    public void Imports_lists_each_function_with_its_dll()
    {
        var imports = Sample().GetTables(InfoType.Imports).Single();

        imports.Columns.ShouldBe(["DLL", "Function", "Hint"]);
        imports.Rows.Select(r => $"{r[0]}!{r[1]}").ShouldBe(["KERNEL32.dll!ExitProcess", "USER32.dll!MessageBoxA", "USER32.dll!#2000"]);
    }

    [Fact]
    public void Exports_lists_each_function_and_any_forwarding()
    {
        var exports = Sample().GetTables(InfoType.Exports).Single();

        exports.Columns.ShouldBe(["Ordinal", "Name", "Address", "Forwarded to"]);
        Column(exports, 0).ShouldBe(["1", "2", "3"]);
        Column(exports, 1).ShouldBe(["Alpha", "Beta", "Gamma"]);
        Column(exports, 3).ShouldBe(["", "", "NTDLL.RtlGetVersion"]);
    }

    [Fact]
    public void Hashes_has_the_file_hashes_and_the_import_hash_but_no_type_reference_hash()
    {
        var hashes = Sample().GetTables(InfoType.Hashes).Single();

        Column(hashes, 0).ShouldBe(["MD5", "SHA-1", "SHA-256", "Import hash (ImpHash)"]);
        Value(hashes, "MD5").Length.ShouldBe(32);
        Value(hashes, "SHA-1").Length.ShouldBe(40);
        Value(hashes, "SHA-256").Length.ShouldBe(64);
    }

    [Fact]
    public void Hashes_are_those_of_the_file()
    {
        var hashes = Sample().GetTables(InfoType.Hashes).Single();

        var bytes = File.ReadAllBytes(SampleDll);
        Value(hashes, "SHA-256").ShouldBe(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), StringCompareShould.IgnoreCase);
        Value(hashes, "MD5").ShouldBe(Convert.ToHexString(System.Security.Cryptography.MD5.HashData(bytes)), StringCompareShould.IgnoreCase);
    }

    [Fact]
    public void Resources_has_the_version_information_and_a_list_of_the_resources()
    {
        var tables = Sample().GetTables(InfoType.Resources);

        tables.Select(t => t.Title).ShouldBe(["Version information", "Resources"]);

        var version = tables[0];
        Value(version, "File version (fixed)").ShouldBe("1.2.3.4");
        Value(version, "CompanyName").ShouldBe("Example Co");

        var resources = tables[1];
        Column(resources, 0).ShouldBe(["Version", "Manifest"]);
        Column(resources, 2).ShouldBe(["0x0409", "0x0409"]);
    }

    [Fact]
    public void A_dot_net_assembly_has_a_type_reference_hash_and_no_native_exports()
    {
        var assembly = ExeFile.Open(typeof(ExeFile).Assembly.Location);

        assembly.GetTables(InfoType.Hashes).Single().Rows.Select(r => r[0]).ShouldContain("Type reference hash (TypeRefHash)");
        assembly.GetTables(InfoType.Basic)[0].Rows.Single(r => r[0] == ".NET")[1].ShouldStartWith("Yes");
    }

    [Fact]
    public void Open_rejects_a_file_that_is_not_a_pe_file()
    {
        var path = Path.Combine(_root.FullName, "not-a-pe.txt");
        File.WriteAllText(path, "Hello, world - this is not a PE file");

        Should.Throw<BadImageFormatException>(() => ExeFile.Open(path));
    }

    [Fact]
    public void Open_rejects_an_empty_file()
    {
        var path = Path.Combine(_root.FullName, "empty.dll");
        File.WriteAllBytes(path, []);

        Should.Throw<BadImageFormatException>(() => ExeFile.Open(path));
    }

    [Fact]
    public void Open_rejects_a_truncated_pe_file()
    {
        var path = Path.Combine(_root.FullName, "truncated.dll");
        File.WriteAllBytes(path, File.ReadAllBytes(SampleDll).Take(100).ToArray());

        Should.Throw<BadImageFormatException>(() => ExeFile.Open(path));
    }

    [Theory]
    [InlineData(InfoType.Imports, 3)]
    [InlineData(InfoType.Exports, 3)]
    public void Every_row_has_a_cell_for_every_column(InfoType type, int expectedRows)
    {
        var table = Sample().GetTables(type).Single();

        table.Rows.Count.ShouldBe(expectedRows);
        table.Rows.ShouldAllBe(r => r.Count == table.Columns.Count);
    }
}
