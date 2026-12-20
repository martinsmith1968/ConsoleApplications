using Snapshooter.Xunit3;

namespace Calendar.Tests;

/// <summary>
/// Snapshots of the calendars, for months well in the past so "today" is never highlighted.
/// </summary>
public partial class OutputTests
{
    [Fact]
    public async Task Month_calendar()
    {
        var result = await Program.Main(["month", "-y", "2024", "-m", "2"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    /// <summary>The "mon" alias runs the month command, so it has to produce exactly what "month" does.</summary>
    [Fact]
    public async Task Month_calendar_via_the_command_alias()
    {
        var result = await Program.Main(["mon", "-y", "2024", "-m", "2"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput, "OutputTests.Month_calendar");
    }

    [Fact]
    public async Task Month_calendar_without_the_header()
    {
        var result = await Program.Main(["month", "-y", "2024", "-m", "2", "--hide-header"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Year_calendar_for_three_months()
    {
        var result = await Program.Main(["year", "-y", "2024", "-t", "3"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Month_calendar_with_an_invalid_month_fails()
    {
        var result = await Program.Main(["month", "-y", "2024", "-m", "13"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }
}
