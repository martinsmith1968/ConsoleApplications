using Snapshooter.Xunit3;
using VarList.Commands;

namespace VarList.Tests;

/// <summary>
/// Output of the listing. It uses the process's own variables (<c>-t Process</c>) and a search that finds only the ones set
/// here, so the output is the same on every machine.
/// </summary>
public partial class OutputTests
{
    private const string Prefix = "VARLISTTEST_";

    private static readonly (string Name, string Value)[] SampleVariables =
    [
        (Prefix + "Banana", "amber"),
        (Prefix + "apple", "green"),
        (Prefix + "Cherry", "[red] & sweet"),   // markup characters must be shown, not parsed
        ("OTHER_" + Prefix + "X", "not matched by Prefix*"),
    ];

    private static void SetSampleVariables()
    {
        foreach (var (name, value) in SampleVariables)
            Environment.SetEnvironmentVariable(name, value, EnvironmentVariableTarget.Process);
    }

    private static void ClearSampleVariables()
    {
        foreach (var (name, _) in SampleVariables)
            Environment.SetEnvironmentVariable(name, null, EnvironmentVariableTarget.Process);
    }

    private static async Task<int> Run(params string[] args)
    {
        SetSampleVariables();
        try
        {
            return await Program.Main(args);
        }
        finally
        {
            ClearSampleVariables();
        }
    }

    [Fact]
    public async Task Search_lists_only_the_matching_variables_as_a_grid()
    {
        var result = await Run("-t", "Process", "-s", Prefix + "*");

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Search_lists_only_the_matching_variables_as_a_table()
    {
        var result = await Run("-t", "Process", "-s", Prefix + "*", "-f", "Table");

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Search_ordered_by_value()
    {
        var result = await Run("-t", "Process", "-s", Prefix + "*", "-o", "Value");

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Search_ignores_case()
    {
        var result = await Run("-t", "Process", "-s", Prefix.ToLowerInvariant() + "APPLE");

        result.ShouldBe(0, OutputText.ToString());
        OutputText.ToString().ShouldContain(Prefix + "apple");
        OutputText.ToString().ShouldNotContain(Prefix + "Banana");
    }

    [Fact]
    public async Task A_grid_has_no_borders_and_a_table_does()
    {
        (await Run("-t", "Process", "-s", Prefix + "apple")).ShouldBe(0);
        var grid = OutputText.ToString();
        OutputText.Clear();

        (await Run("-t", "Process", "-s", Prefix + "apple", "-f", "Table")).ShouldBe(0);
        var table = OutputText.ToString();

        grid.ShouldNotContain("│");
        table.ShouldContain("│");
    }

    [Fact]
    public async Task A_search_that_matches_nothing_is_an_error()
    {
        var result = await Run("-t", "Process", "-s", "NO_SUCH_VARIABLE_*");

        result.ShouldBe(1);
        OutputText.ToString().ShouldNotContain("Name");
    }

    [Theory]
    [InlineData(null, "anything", true)]
    [InlineData("", "anything", true)]
    [InlineData("PATH", "path", true)]
    [InlineData("PATH", "PATHEXT", false)]
    [InlineData("PATH*", "PATHEXT", true)]
    [InlineData("*PATH", "MY_PATH", true)]
    [InlineData("P?TH", "PATH", true)]
    [InlineData("P?TH", "PTH", false)]
    [InlineData("A.C", "ABC", false)]          // other regular expression characters are plain characters
    [InlineData("A.C", "A.C", true)]
    [InlineData("(x)", "(x)", true)]
    public void Matches_treats_star_and_question_mark_as_wildcards_and_ignores_case(string? search, string name, bool expected)
    {
        VarListCommand.Matches(name, search).ShouldBe(expected);
    }
}
