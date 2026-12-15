using ExeInfo.Services;
using Snapshooter;
using Snapshooter.Xunit3;
using Spectre.Console;

namespace ExeInfo.Tests;

/// <summary>
/// Snapshots of each kind of information, for Fixtures\sample.dll - a small file built by make_sample_pe.py, so that
/// its contents (and so the output) are the same on every machine.
/// </summary>
public partial class OutputTests
{
    private static string SampleDll => Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample.dll");

    [Fact]
    public async Task Basic_and_Sections_are_shown_if_no_type_is_asked_for()
    {
        var result = await Program.Main([SampleDll]);

        result.ShouldBe(0, OutputText.ToString());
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
    public async Task Each_type_of_information(string type)
    {
        var result = await Program.Main([SampleDll, "-t", type]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, SnapshotNameExtension.Create(type));
    }

    [Fact]
    public async Task Types_are_shown_in_the_order_asked_for()
    {
        var result = await Program.Main([SampleDll, "-t", "Hashes", "-t", "Exports", "-t", "Imports"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task All_the_types_together()
    {
        var result = await Program.Main([SampleDll, "-t", "Basic", "-t", "Sections", "-t", "Imports", "-t", "Exports", "-t", "Hashes", "-t", "Resources"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_type_given_twice_is_only_shown_once()
    {
        (await Program.Main([SampleDll, "-t", "Imports"])).ShouldBe(0);
        var once = OutputText.ToString();
        OutputText.Clear();

        (await Program.Main([SampleDll, "-t", "Imports", "-t", "Imports"])).ShouldBe(0);

        OutputText.ToString().ShouldBe(once);
    }

    [Fact]
    public async Task Type_names_can_be_in_any_case()
    {
        // (it is the option and command names that are case sensitive - see CommonCommandApp.Configure - not enum values)
        (await Program.Main([SampleDll, "-t", "Imports"])).ShouldBe(0);
        var proper = OutputText.ToString();
        OutputText.Clear();

        (await Program.Main([SampleDll, "-t", "imports"])).ShouldBe(0);

        OutputText.ToString().ShouldBe(proper);
    }

    [Fact]
    public async Task A_dot_net_assembly_is_recognised()
    {
        // The app's own assembly - what it contains varies from build to build, so only the stable facts are checked
        var assembly = typeof(Program).Assembly.Location;

        var result = await Program.Main([assembly, "-t", "Basic", "-t", "Hashes"]);

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldContain(".NET");
        OutputText.ToString().ShouldContain("Yes (runtime");
        OutputText.ToString().ShouldContain("Type reference hash");
        OutputText.ToString().ShouldContain("SHA-256");
    }

    [Fact]
    public async Task A_missing_file_fails()
    {
        var result = await Program.Main([Path.Combine(AppContext.BaseDirectory, "no-such-file.dll")]);

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain("does not exist");
    }

    [Fact]
    public async Task A_file_that_is_not_a_pe_file_fails()
    {
        var path = Path.Combine(Path.GetTempPath(), $"exeinfo-{Guid.NewGuid():N}.txt");
        File.WriteAllText(path, "This is not an executable");

        try
        {
            var result = await Program.Main([path]);

            result.ShouldBe(1);
            ErrorText.ToString().ShouldContain("Not a Windows executable or DLL");
            OutputText.ToString().ShouldBeEmpty();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task An_unknown_type_fails_and_lists_the_valid_ones()
    {
        var result = await Program.Main([SampleDll, "-t", "Bogus"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task No_file_name_fails()
    {
        var result = await Program.Main([]);

        result.ShouldBe(1);
    }

    [Fact]
    public void Values_from_the_file_are_written_as_text_not_markup()
    {
        // e.g. a version string like "[Debug]" - or "[red]" - must not be treated as markup (or crash)
        InfoRenderer.Write(InfoTable.PropertyValue("Test", [("Name [x]", "[red]value[/] [oops")]));

        OutputText.ToString().ShouldContain("Name [x]");
        OutputText.ToString().ShouldContain("[red]value[/] [oops");
    }

    [Fact]
    public void An_empty_table_is_written_as_none()
    {
        InfoRenderer.Write(new InfoTable("Exports", ["Ordinal", "Name"], []));

        OutputText.ToString().Trim().ShouldBe("Exports: (none)");
    }
}
