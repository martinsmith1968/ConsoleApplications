using BackgroundTimer.Services;

namespace BackgroundTimer.Tests;

public sealed class TimerFormatterTests
{
    private static readonly DateTimeOffset Moment = new(new DateTime(2026, 3, 4, 15, 7, 9, DateTimeKind.Local));

    [Theory]
    [InlineData(0, "0 seconds")]
    [InlineData(5, "5 seconds")]
    [InlineData(65, "1 minutes, 5 seconds")]
    [InlineData(3605, "1 hours, 0 minutes, 5 seconds")]
    [InlineData(90061, "1 days, 1 hours, 1 minutes, 1 seconds")]
    public void The_elapsed_time_leaves_off_the_units_at_the_start_that_are_nothing(int seconds, string expected)
    {
        TimerFormatter.FormatElapsed(TimeSpan.FromSeconds(seconds), TimerFormatter.DefaultElapsedFormat).ShouldBe(expected);
    }

    [Fact]
    public void A_format_of_its_own_is_not_trimmed_of_anything_but_the_default_wording()
    {
        TimerFormatter.FormatElapsed(TimeSpan.FromSeconds(65), "{hours}:{minutes}:{seconds}").ShouldBe("0:1:5");
    }

    [Fact]
    public void Times_over_a_day_count_the_days()
    {
        TimerFormatter.FormatElapsed(TimeSpan.FromDays(40) + TimeSpan.FromMinutes(3), "{days}d {hours}h {minutes}m").ShouldBe("40d 0h 3m");
    }

    [Theory]
    [InlineData("%Y-%m-%d %H:%M:%S", "2026-03-04 15:07:09")]
    [InlineData("%F %T", "2026-03-04 15:07:09")]
    [InlineData("%d/%m/%y %I:%M %p", "04/03/26 03:07 PM")]
    [InlineData("%a %A %b %B %j", "Wed Wednesday Mar March 063")]
    [InlineData("100%% sure", "100% sure")]
    [InlineData("%Q stays, and so does a trailing %", "%Q stays, and so does a trailing %")]
    public void Time_codes_are_replaced(string format, string expected)
    {
        TimerFormatter.FormatTime(Moment, format).ShouldBe(expected);
    }

    [Fact]
    public void A_timer_fills_in_every_placeholder()
    {
        var timer = TimerEntry.StartNew("build", Moment);

        TimerFormatter.Format(timer, "{name}/{action}/{state}/{minutes}m/%H:%M", "stopped", Moment.AddMinutes(2))
            .ShouldBe("build/stopped/Active/2m/15:07");
    }

    [Fact]
    public void A_name_that_looks_like_a_placeholder_or_a_time_code_is_left_as_it_is()
    {
        var timer = TimerEntry.StartNew("{state} %Y 0 days, ", Moment);

        TimerFormatter.Format(timer, "{name}!", "x", Moment).ShouldBe("{state} %Y 0 days, !");
    }
}
