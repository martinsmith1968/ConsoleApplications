using System.Text.Json;
using Snapshooter;
using Snapshooter.Xunit3;

namespace BackgroundTimer.Tests;

/// <summary>List and purge.</summary>
public sealed partial class OutputTests
{
    /// <summary>
    /// "charlie" (running), started first; a minute later "bravo", paused after 10 seconds; 50 seconds after that "alpha"; and then 100
    /// seconds go by. So charlie has run 220 seconds, bravo 10 and alpha 100.
    /// </summary>
    private async Task StartThreeTimers()
    {
        await Output("start", "charlie", "-q");
        Advance(60);
        await Output("start", "bravo", "-q");
        Advance(10);
        await Output("pause", "bravo", "-s-");
        Advance(50);
        await Output("start", "alpha", "-q");
        Advance(100);
    }

    [Fact]
    public async Task List_with_nothing_started()
    {
        var result = await Run("list");

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task List_shows_each_timer_in_name_order()
    {
        await StartThreeTimers();

        var result = await Run("list");

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Theory]
    [InlineData("Name", false, "alpha,bravo,charlie")]
    [InlineData("Name", true, "charlie,bravo,alpha")]
    [InlineData("Start", false, "charlie,bravo,alpha")]
    [InlineData("Start", true, "alpha,bravo,charlie")]
    [InlineData("State", false, "alpha,charlie,bravo")]   // Active, Active, Inactive
    [InlineData("Elapsed", false, "bravo,alpha,charlie")]
    [InlineData("Elapsed", true, "charlie,alpha,bravo")]
    public async Task List_can_be_put_in_order(string sortBy, bool reverse, string expected)
    {
        await StartThreeTimers();

        var args = new List<string> { "list", "-o", "Custom", "--fmt", "{name}", "-s", sortBy };
        if (reverse)
            args.Add("-r");

        var lines = (await Output([.. args])).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        lines.TakeWhile(l => !l.StartsWith("Found")).ShouldBe(expected.Split(','));
    }

    [Fact]
    public async Task List_as_csv()
    {
        await StartThreeTimers();

        var result = await Run("list", "-o", "Csv");

        result.ShouldBe(0, ErrorText.ToString());
        NormalisedOutput.ShouldStartWith("Name,Started,State,ElapsedSeconds");
        OutputText.ToString().ShouldNotContain("Found");
        Snapshot.Match(NormalisedOutput.Replace(Start.ToLocalTime().ToString("zzz"), "{OFFSET}"));
    }

    [Fact]
    public async Task List_as_json()
    {
        await StartThreeTimers();

        var result = await Run("list", "-o", "Json");

        result.ShouldBe(0, ErrorText.ToString());
        using var json = JsonDocument.Parse(OutputText.ToString());
        var timers = json.RootElement.EnumerateArray().ToList();
        timers.Select(t => t.GetProperty("name").GetString()).ShouldBe(["alpha", "bravo", "charlie"]);
        timers.Select(t => t.GetProperty("state").GetString()).ShouldBe(["Active", "Inactive", "Active"]);
        timers.Select(t => t.GetProperty("elapsedSeconds").GetInt64()).ShouldBe([100L, 10L, 220L]);
    }

    [Fact]
    public async Task List_with_a_format_of_its_own()
    {
        await StartThreeTimers();

        var result = await Run("list", "-o", "Custom", "--fmt", "{name} ({state}) since %H:%M:%S - {minutes}m {seconds}s");

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task List_with_a_custom_output_needs_a_format()
    {
        var result = await Run("list", "-o", "Custom");

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain("CustomFormat is required");
    }

    [Fact]
    public async Task List_does_not_change_the_timers()
    {
        await StartThreeTimers();
        var before = File.ReadAllBytes(DataFile);

        await Output("list");

        File.ReadAllBytes(DataFile).ShouldBe(before);
    }

    // ---------------------------------------------------------------------------------------------- purge

    /// <summary>"old" was started 3 days ago and is running, "older" 40 days ago and is paused, and "new" is just started.</summary>
    private async Task StartOldTimers()
    {
        _now = Start.AddDays(-40);
        await Output("start", "older", "-q");
        await Output("pause", "older", "-s-");

        _now = Start.AddDays(-3);
        await Output("start", "old", "-q");

        _now = Start;
        await Output("start", "new", "-q");
    }

    private async Task<string> TimerNames() => string.Join(",", (await Output("list", "-o", "Custom", "--fmt", "{name}"))
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).TakeWhile(l => !l.StartsWith("Found")));

    [Fact]
    public async Task Purge_removes_what_was_started_before_a_number_of_days_ago()
    {
        await StartOldTimers();

        var result = await Run("purge", "-d", "30");

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
        (await TimerNames()).ShouldBe("new,old");
    }

    [Fact]
    public async Task Purge_by_days_counts_from_the_start_of_today()
    {
        await StartOldTimers();

        // 3 days ago at 09:30 is before the start of the day 3 days ago... but not before the start of the day 4 days ago
        await Output("purge", "-d", "3");
        (await TimerNames()).ShouldBe("new,old");

        await Output("purge", "-d", "2");
        (await TimerNames()).ShouldBe("new");
    }

    [Fact]
    public async Task Purge_by_hours()
    {
        await StartOldTimers();
        _now = Start.AddHours(5);

        await Output("purge", "-H", "6");   // the two started days ago go
        (await TimerNames()).ShouldBe("new");

        await Output("purge", "-H", "4");   // "new" was started 5 hours ago
        (await TimerNames()).ShouldBe(string.Empty);
    }

    [Fact]
    public async Task Purge_can_be_limited_to_a_state()
    {
        await StartOldTimers();

        await Output("purge", "-d", "1", "-s", "Active");
        (await TimerNames()).ShouldBe("new,older");

        await Output("purge", "-d", "1", "-s", "Inactive");
        (await TimerNames()).ShouldBe("new");
    }

    [Fact]
    public async Task Purge_that_finds_nothing_says_so_and_leaves_the_file_alone()
    {
        await StartOldTimers();
        var before = File.ReadAllBytes(DataFile);

        var text = await Output("purge", "-d", "100");

        text.ShouldContain("Stopwatches deleted: 0");
        File.ReadAllBytes(DataFile).ShouldBe(before);
    }

    [Fact]
    public async Task Purge_verbose_says_what_it_ignores()
    {
        await StartOldTimers();

        var result = await Run("purge", "-d", "30", "-s", "Active", "-v");

        result.ShouldBe(0, ErrorText.ToString());
        // The data file is replaced before Normalise, which would otherwise have already replaced the user's
        // profile folder within the path (the temp folder sits under it on some machines, including CI)
        Snapshot.Match(Normalise(OutputText.ToString().Replace(DataFile, "{DATAFILE}")));
    }

    [Theory]
    [InlineData("purge", "Only one of Days or Hours can be given", "-d", "1", "-H", "1")]
    [InlineData("purge", "One of Days or Hours must be given")]
    [InlineData("purge", "Days must be 0 or greater", "-d", "-1")]
    [InlineData("purge", "Hours must be 0 or greater", "-H", "-1")]
    public async Task Purge_needs_one_age_and_it_must_not_be_negative(string command, string message, params string[] args)
    {
        var result = await Run([command, .. args]);

        result.ShouldNotBe(0);
        OutputText.ToString().ShouldContain(message);
    }
}
