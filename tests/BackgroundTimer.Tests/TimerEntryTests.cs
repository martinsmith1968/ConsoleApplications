using BackgroundTimer.Services;

namespace BackgroundTimer.Tests;

public sealed class TimerEntryTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void A_new_timer_is_running_from_when_it_was_started()
    {
        var timer = TimerEntry.StartNew("a", Start);

        timer.State.ShouldBe(TimerState.Active);
        timer.Started.ShouldBe(Start);
        timer.GetElapsed(Start).ShouldBe(TimeSpan.Zero);
        timer.GetElapsed(Start.AddSeconds(90)).ShouldBe(TimeSpan.FromSeconds(90));
    }

    [Fact]
    public void Pausing_keeps_the_time_so_far_and_stops_counting()
    {
        var timer = TimerEntry.StartNew("a", Start);

        timer.Pause(Start.AddSeconds(30));

        timer.State.ShouldBe(TimerState.Inactive);
        timer.ResumedAt.ShouldBeNull();
        timer.GetElapsed(Start.AddHours(5)).ShouldBe(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Resuming_carries_on_from_the_time_so_far_and_keeps_the_original_start()
    {
        var timer = TimerEntry.StartNew("a", Start);
        timer.Pause(Start.AddSeconds(30));

        timer.Resume(Start.AddSeconds(100));

        timer.State.ShouldBe(TimerState.Active);
        timer.Started.ShouldBe(Start);
        timer.GetElapsed(Start.AddSeconds(110)).ShouldBe(TimeSpan.FromSeconds(40));
    }

    [Fact]
    public void Pausing_a_paused_timer_and_resuming_a_running_one_change_nothing()
    {
        var timer = TimerEntry.StartNew("a", Start);
        timer.Resume(Start.AddSeconds(50));   // running already - not restarted
        timer.GetElapsed(Start.AddSeconds(60)).ShouldBe(TimeSpan.FromSeconds(60));

        timer.Pause(Start.AddSeconds(60));
        timer.Pause(Start.AddSeconds(500));
        timer.GetElapsed(Start.AddSeconds(900)).ShouldBe(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public void A_clock_that_goes_back_does_not_take_time_off()
    {
        var timer = TimerEntry.StartNew("a", Start);

        timer.GetElapsed(Start.AddSeconds(-30)).ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void What_can_be_done_depends_on_the_state()
    {
        var timer = TimerEntry.StartNew("a", Start);
        (timer.CanPause, timer.CanResume).ShouldBe((true, false));

        timer.Pause(Start);
        (timer.CanPause, timer.CanResume).ShouldBe((false, true));
    }
}
