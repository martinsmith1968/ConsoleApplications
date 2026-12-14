using System.Text.RegularExpressions;
using Snapshooter;
using Snapshooter.Xunit3;

namespace SpecialFolders.Tests;

/// <summary>
/// Special folder locations are different on every machine, so these only use UserProfile - the one place whose
/// path is replaced by a placeholder in the output (see <see cref="ConsoleApplications.Tests.Common.BaseOutputTest"/>).
/// </summary>
public partial class OutputTests
{
    /// <summary>
    /// Tables and grids are sized to the longest path, which is different on every machine (and is worked out before the
    /// path is replaced by its placeholder) - so squash the borders and padding that depend on it.
    /// </summary>
    private string PathAgnosticOutput
    {
        get
        {
            var text = NormalisedOutput.Replace("\r\n", "\n");

            text = Regex.Replace(text, "─+", "──");
            text = Regex.Replace(text, " +(?=│)", " ");
            text = Regex.Replace(text, " +$", string.Empty, RegexOptions.Multiline);

            return text;
        }
    }

    [Fact]
    public async Task One_folder_as_plain_text()
    {
        var result = await Program.Main(["UserProfile"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task One_folder_with_line_number_and_id()
    {
        var result = await Program.Main(["UserProfile", "-l", "-i"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task One_folder_as_a_table()
    {
        var result = await Program.Main(["UserProfile", "-w", "Table"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(PathAgnosticOutput);
    }

    [Fact]
    public async Task One_folder_as_a_table_with_line_number_and_id()
    {
        var result = await Program.Main(["UserProfile", "-w", "Table", "-l", "-i"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(PathAgnosticOutput);
    }

    [Theory]
    [InlineData("", "none")]
    [InlineData("-l", "line_number")]
    [InlineData("-i", "id")]
    [InlineData("-l -i", "line_number_and_id")]
    public async Task One_folder_as_a_grid_whatever_columns_are_shown(string options, string name)
    {
        // The grid used to fail unless both -l and -i were given
        var args = new[] { "UserProfile", "-w", "Grid" }.Concat(options.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray();

        var result = await Program.Main(args);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(PathAgnosticOutput, SnapshotNameExtension.Create(name));
    }

    [Fact]
    public async Task An_unknown_folder_name_fails()
    {
        // (The message lists every valid folder name, which isn't worth pinning in a snapshot)
        var result = await Program.Main(["NoSuchFolder"]);

        result.ShouldBe(1);
        var text = OutputText.ToString();
        text.ShouldContain("'NoSuchFolder' is not a valid SpecialFolder. Valid values are: Desktop,");
        text.ShouldNotContain("Nullable");
        text.ShouldNotContain("''");
    }

    [Fact]
    public async Task Listing_every_folder_includes_the_user_profile()
    {
        var result = await Program.Main(["-s", "Name"]);

        result.ShouldBe(0, OutputText.ToString());
        NormalisedOutput.ShouldContain("UserProfile");
        NormalisedOutput.ShouldContain("{USERPROFILE}");
    }
}
