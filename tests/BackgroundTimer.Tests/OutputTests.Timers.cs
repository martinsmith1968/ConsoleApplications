using System.Text.Json;
using Snapshooter.Xunit3;

namespace BackgroundTimer.Tests;

/// <summary>Start, elapsed, pause, resume, stop and cancel.</summary>
public sealed partial class OutputTests
{
    [Fact]
    public async Task Start_says_when_it_started()
    {
        var result = await Run("start", "build");

        result.ShouldBe(0, ErrorText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task Start_can_be_quiet()
    {
        (await Output("start", "build", "-q")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Start_of_a_name_that_is_there_fails_and_leaves_it_running()
    {
        await Output("start", "build");
        Advance(30);

        (await Run("start", "build")).ShouldBe(1);
        OutputText.ToString().ShouldContain("Stopwatch 'build' already exists");

        OutputText.Clear();
        (await Output("elapsed", "build")).ShouldBe("build: Active - 30 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Start_with_force_starts_it_again()
    {
        await Output("start", "build");
        Advance(30);

        await Output("start", "build", "-f", "-q");
        Advance(5);

        (await Output("elapsed", "build")).ShouldBe("build: Active - 5 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Names_are_not_case_sensitive()
    {
        await Output("start", "Build");
        Advance(7);

        (await Output("elapsed", "BUILD")).ShouldBe("Build: Active - 7 seconds" + Environment.NewLine);
        (await Run("start", "build")).ShouldBe(1);
    }

    [Theory]
    [InlineData(0, "build: Active - 0 seconds")]
    [InlineData(59, "build: Active - 59 seconds")]
    [InlineData(90, "build: Active - 1 minutes, 30 seconds")]
    [InlineData(3723, "build: Active - 1 hours, 2 minutes, 3 seconds")]
    [InlineData(93784, "build: Active - 1 days, 2 hours, 3 minutes, 4 seconds")]
    public async Task Elapsed_shows_how_long_it_has_run(int seconds, string expected)
    {
        await Output("start", "build");
        Advance(seconds);

        (await Output("elapsed", "build")).ShouldBe(expected + Environment.NewLine);
    }

    [Fact]
    public async Task Elapsed_does_not_interrupt_it()
    {
        await Output("start", "build");
        Advance(10);
        await Output("elapsed", "build");
        Advance(10);

        (await Output("elapsed", "build")).ShouldBe("build: Active - 20 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Elapsed_can_add_text_and_use_its_own_format()
    {
        await Output("start", "build");
        Advance(125);

        (await Output("elapsed", "build", "-a", "Compiled")).ShouldBe("build: Active - 2 minutes, 5 seconds - Compiled" + Environment.NewLine);
        (await Output("elapsed", "build", "-e", "{name} took {minutes}m {seconds}s (started %H:%M)"))
            .ShouldBe("build took 2m 5s (started 09:30)" + Environment.NewLine);
    }

    [Fact]
    public async Task Pause_keeps_the_time_so_far_and_stops_counting()
    {
        await Output("start", "build");
        Advance(60);

        (await Output("pause", "build")).ShouldBe("build: paused - 1 minutes, 0 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Time_that_passes_while_paused_is_not_counted()
    {
        await Output("start", "build");
        Advance(60);
        await Output("pause", "build");

        Advance(3600);
        (await Output("elapsed", "build")).ShouldBe("build: Inactive - 1 minutes, 0 seconds" + Environment.NewLine);

        await Output("resume", "build");
        Advance(30);

        (await Output("elapsed", "build")).ShouldBe("build: Active - 1 minutes, 30 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Pause_and_resume_can_be_done_many_times()
    {
        await Output("start", "build");

        for (var i = 0; i < 3; i++)
        {
            Advance(10);
            await Output("pause", "build");
            Advance(1000);
            await Output("resume", "build");
        }

        Advance(5);

        (await Output("elapsed", "build")).ShouldBe("build: Active - 35 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Resume_says_it_has_resumed_and_can_show_the_time()
    {
        await Output("start", "build");
        Advance(75);
        await Output("pause", "build");

        (await Output("resume", "build")).ShouldBe("build resumed" + Environment.NewLine);

        await Output("pause", "build");
        (await Output("resume", "build", "-s")).ShouldBe("build resumed" + Environment.NewLine + "build: Active - 1 minutes, 15 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Pause_of_one_that_is_paused_fails_unless_told_not_to_mind()
    {
        await Output("start", "build");
        Advance(10);
        await Output("pause", "build");
        Advance(10);

        (await Run("pause", "build")).ShouldBe(1);
        OutputText.ToString().ShouldContain("is not in the correct state to pause - Inactive");

        OutputText.Clear();
        (await Output("pause", "build", "-i")).ShouldBe("build: paused - 10 seconds" + Environment.NewLine);
    }

    [Fact]
    public async Task Resume_of_one_that_is_running_fails_unless_told_not_to_mind()
    {
        await Output("start", "build");
        Advance(10);

        (await Run("resume", "build")).ShouldBe(1);
        OutputText.ToString().ShouldContain("is not in the correct state to resume - Active");

        OutputText.Clear();
        (await Output("resume", "build", "-i")).ShouldBe("build resumed" + Environment.NewLine);

        Advance(5);
        (await Output("elapsed", "build")).ShouldBe("build: Active - 15 seconds" + Environment.NewLine);   // and not restarted
    }

    [Fact]
    public async Task Stop_shows_the_time_and_forgets_the_timer()
    {
        await Output("start", "build");
        Advance(160);

        (await Output("stop", "build")).ShouldBe("build: stopped - 2 minutes, 40 seconds" + Environment.NewLine);

        (await Run("elapsed", "build")).ShouldBe(1);
        OutputText.ToString().ShouldContain("Stopwatch 'build' not found");
    }

    [Fact]
    public async Task Stop_of_a_paused_timer_shows_its_time_so_far()
    {
        await Output("start", "build");
        Advance(40);
        await Output("pause", "build");
        Advance(500);

        (await Output("stop", "build", "-a", "All done")).ShouldBe("build: stopped - 40 seconds - All done" + Environment.NewLine);
    }

    [Fact]
    public async Task Stop_can_be_told_not_to_show_the_time()
    {
        await Output("start", "build");
        Advance(5);

        (await Output("stop", "build", "-s-")).ShouldBeEmpty();
        (await Run("elapsed", "build")).ShouldBe(1);
    }

    [Fact]
    public async Task Cancel_forgets_the_timer_without_a_word()
    {
        await Output("start", "build");
        Advance(5);

        (await Output("cancel", "build")).ShouldBeEmpty();
        (await Run("elapsed", "build")).ShouldBe(1);
    }

    [Theory]
    [InlineData("elapsed")]
    [InlineData("stop")]
    [InlineData("cancel")]
    [InlineData("pause")]
    [InlineData("resume")]
    public async Task A_timer_that_is_not_there_fails(string command)
    {
        var result = await Run(command, "nope");

        result.ShouldBe(1);
        OutputText.ToString().ShouldContain("Stopwatch 'nope' not found");
    }

    [Fact]
    public async Task Verbose_output_says_which_file_and_which_timer()
    {
        await Output("start", "build", "-v");
        OutputText.Clear();

        var text = await Output("elapsed", "build", "-v");

        text.ShouldContain($"Accessing Data File: {DataFile}");
        text.ShouldContain("build 2026-03-14 09:30:00 - Active");
    }

    [Fact]
    public async Task The_data_file_is_json_and_its_folder_is_made()
    {
        var path = Path.Combine(_root.FullName, "a", "b", "timers.json");

        (await Program.Main(["start", "build", "-q", "--df", path])).ShouldBe(0, OutputText.ToString());

        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var timer = json.RootElement.GetProperty("timers").EnumerateArray().Single();
        timer.GetProperty("name").GetString().ShouldBe("build");
        timer.GetProperty("state").GetString().ShouldBe("Active");
        timer.GetProperty("accumulatedSeconds").GetDouble().ShouldBe(0);
    }

    [Fact]
    public async Task A_data_file_that_is_not_json_is_an_error_and_is_left_alone()
    {
        File.WriteAllText(DataFile, "this is not json");

        (await Run("start", "build")).ShouldBe(1);

        OutputText.ToString().ShouldContain("The data file is not valid");
        File.ReadAllText(DataFile).ShouldBe("this is not json");
    }

    [Fact]
    public async Task A_name_must_be_given()
    {
        (await Run("start")).ShouldNotBe(0);
        (await Run("start", " ")).ShouldNotBe(0);
    }
}
