using Snapshooter;
using Snapshooter.Xunit3;

namespace ExeInfo.Tests;

/// <summary>
/// Wildcards, several files, and CSV - end to end. These run in a folder of their own (a.dll, b.dll and sub\a.dll are
/// copies of the sample, c.exe too, and notpe.dll is not a PE file), so the current folder is changed: the tests in
/// this class run one after another, and no other class uses it.
/// </summary>
public partial class OutputTests : IDisposable
{
    private readonly string _originalDirectory = Directory.GetCurrentDirectory();
    private readonly DirectoryInfo _work = Directory.CreateTempSubdirectory("ExeInfoWildcardTests");

    public void Dispose()
    {
        Directory.SetCurrentDirectory(_originalDirectory);
        _work.Delete(true);
    }

    private void UseWorkFolder()
    {
        foreach (var name in new[] { "a.dll", "b.dll", "c.exe", Path.Combine("sub", "a.dll") })
        {
            var path = Path.Combine(_work.FullName, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.Copy(SampleDll, path);
        }

        File.WriteAllText(Path.Combine(_work.FullName, "notpe.dll"), "This is not a PE file");
        File.WriteAllText(Path.Combine(_work.FullName, "readme.txt"), "Hello");

        Directory.SetCurrentDirectory(_work.FullName);
    }

    // ---------------------------------------------------------------------------------------------- Display

    [Fact]
    public async Task A_wildcard_shows_each_file_under_its_name()
    {
        UseWorkFolder();

        var result = await Program.Main(["?.dll", "-t", "Hashes"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_wildcard_that_finds_one_file_still_shows_its_name()
    {
        UseWorkFolder();

        var result = await Program.Main(["*.exe", "-t", "Exports"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Several_files_are_each_shown_under_their_name()
    {
        UseWorkFolder();

        var result = await Program.Main(["c.exe", "b.dll", "-t", "Exports"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task One_file_is_not_shown_under_its_name()
    {
        UseWorkFolder();

        var result = await Program.Main(["c.exe", "-t", "Exports"]);

        result.ShouldBe(0, ErrorText.ToString());
        OutputText.ToString().ShouldNotContain("c.exe");
    }

    [Fact]
    public async Task The_folder_is_shown_as_it_was_typed()
    {
        UseWorkFolder();

        var result = await Program.Main(["sub/*.dll", "-t", "Exports"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_file_that_is_not_a_pe_file_is_reported_and_the_rest_are_still_shown()
    {
        UseWorkFolder();

        var result = await Program.Main(["*.dll", "-t", "Exports"]);

        result.ShouldBe(1);
        ErrorText.ToString().ShouldContain("notpe.dll");
        ErrorText.ToString().ShouldContain("Not a Windows executable or DLL");
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_wildcard_that_matches_nothing_fails()
    {
        UseWorkFolder();

        var result = await Program.Main(["*.zzz"]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain("No files match: *.zzz");
    }

    [Fact]
    public async Task A_wildcard_in_the_folder_part_matches_the_folders_that_fit()
    {
        UseWorkFolder();

        var result = await Program.Main(["s*/a.dll", "-t", "Exports"]);

        result.ShouldBe(0, ErrorText.ToString());
        OutputText.ToString().ShouldContain(Path.Combine("sub", "a.dll"));
    }

    [Fact]
    public async Task Two_stars_search_the_sub_folders_too()
    {
        UseWorkFolder();

        var result = await Program.Main(["**/a.dll", "-t", "Exports"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Two_stars_as_xml()
    {
        UseWorkFolder();

        var result = await Program.Main(["**/a.dll", "-t", "Exports", "-o", "Xml"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    // ---------------------------------------------------------------------------------------------- CSV

    [Theory]
    [InlineData("Basic")]
    [InlineData("Sections")]
    [InlineData("Imports")]
    [InlineData("Exports")]
    [InlineData("Hashes")]
    [InlineData("Resources")]
    [InlineData("Signature")]
    [InlineData("DotNet")]
    public async Task Each_type_as_csv(string type)
    {
        var result = await Program.Main([SampleDll, "-t", type, "-o", "Csv"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(type));
    }

    [Fact]
    public async Task Several_types_as_csv_are_a_block_each()
    {
        var result = await Program.Main([SampleDll, "-t", "Exports", "-t", "Hashes", "-o", "Csv"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_wildcard_as_csv_has_a_file_column()
    {
        UseWorkFolder();

        var result = await Program.Main(["?.dll", "-t", "Imports", "-o", "Csv"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_wildcard_that_finds_one_file_as_csv_still_has_a_file_column()
    {
        UseWorkFolder();

        var result = await Program.Main(["*.exe", "-t", "Exports", "-o", "Csv"]);

        result.ShouldBe(0, ErrorText.ToString());
        OutputText.ToString().ShouldStartWith("File,Table,");
    }

    [Fact]
    public async Task One_file_as_csv_has_no_file_column()
    {
        var result = await Program.Main([SampleDll, "-t", "Exports", "-o", "Csv"]);

        result.ShouldBe(0, ErrorText.ToString());
        OutputText.ToString().ShouldStartWith("Table,");
        OutputText.ToString().ShouldNotContain("File,");
    }

    [Fact]
    public async Task Errors_are_not_mixed_into_the_csv()
    {
        UseWorkFolder();

        var result = await Program.Main(["*.dll", "-t", "Exports", "-o", "Csv"]);

        result.ShouldBe(1);
        ErrorText.ToString().ShouldContain("notpe.dll");
        OutputText.ToString().ShouldNotContain("ERROR");
        OutputText.ToString().ShouldNotContain("notpe.dll");
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_file_that_is_not_a_pe_file_gives_no_csv_at_all()
    {
        UseWorkFolder();

        var result = await Program.Main(["notpe.dll", "-o", "Csv"]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldBeEmpty();
    }

    [Fact]
    public async Task The_output_type_is_not_case_sensitive()
    {
        (await Program.Main([SampleDll, "-t", "Exports", "-o", "Csv"])).ShouldBe(0);
        var csv = OutputText.ToString();
        OutputText.Clear();

        (await Program.Main([SampleDll, "-t", "Exports", "-o", "CSV"])).ShouldBe(0);

        OutputText.ToString().ShouldBe(csv);
    }

    [Fact]
    public async Task Display_is_the_default_output_type()
    {
        (await Program.Main([SampleDll, "-t", "Exports"])).ShouldBe(0);
        var defaulted = OutputText.ToString();
        OutputText.Clear();

        (await Program.Main([SampleDll, "-t", "Exports", "-o", "Display"])).ShouldBe(0);

        OutputText.ToString().ShouldBe(defaulted);
    }

    [Fact]
    public async Task An_unknown_output_type_fails_and_lists_the_valid_ones()
    {
        var result = await Program.Main([SampleDll, "-o", "Yaml"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Theory]
    [InlineData("Basic")]
    [InlineData("Sections")]
    [InlineData("Imports")]
    [InlineData("Exports")]
    [InlineData("Hashes")]
    [InlineData("Resources")]
    [InlineData("Signature")]
    [InlineData("DotNet")]
    public async Task Each_type_as_json(string type)
    {
        // (A file in the work folder, so that its name in the output is the same on every machine)
        UseWorkFolder();

        var result = await Program.Main(["a.dll", "-t", type, "-o", "Json"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(type));
    }

    [Theory]
    [InlineData("Basic")]
    [InlineData("Sections")]
    [InlineData("Imports")]
    [InlineData("Exports")]
    [InlineData("Hashes")]
    [InlineData("Resources")]
    [InlineData("Signature")]
    [InlineData("DotNet")]
    public async Task Each_type_as_xml(string type)
    {
        // (A file in the work folder, so that its name in the output is the same on every machine)
        UseWorkFolder();

        var result = await Program.Main(["a.dll", "-t", type, "-o", "Xml"]);

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(type));
    }

    [Fact]
    public async Task A_wildcard_as_json_is_an_array_with_a_file_each()
    {
        UseWorkFolder();

        var result = await Program.Main(["?.dll", "-t", "Imports", "-o", "Json"]);

        result.ShouldBe(0, ErrorText.ToString());
        using var json = System.Text.Json.JsonDocument.Parse(OutputText.ToString());
        json.RootElement.GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task A_file_that_is_not_a_pe_file_gives_no_json_at_all()
    {
        UseWorkFolder();

        var result = await Program.Main(["notpe.dll", "-o", "Json"]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldBeEmpty();
    }
}
