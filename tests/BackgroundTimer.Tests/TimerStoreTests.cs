using BackgroundTimer.Services;

namespace BackgroundTimer.Tests;

public sealed class TimerStoreTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("TimerStoreTests");

    public void Dispose() => _root.Delete(true);

    private TimerStore Store(string name = "timers.json") => new(Path.Combine(_root.FullName, name));

    [Fact]
    public void Reading_a_file_that_is_not_there_gives_no_timers_and_makes_nothing()
    {
        var store = Store();

        store.Read().ShouldBeEmpty();
        File.Exists(store.Path).ShouldBeFalse();
    }

    [Fact]
    public void An_update_makes_the_file_and_its_folder()
    {
        var store = Store(Path.Combine("a", "b", "timers.json"));

        store.Update(timers => { timers.Add(TimerEntry.StartNew("x", Now)); return true; });

        store.Read().Select(t => t.Name).ShouldBe(["x"]);
    }

    [Fact]
    public void What_is_saved_is_what_is_read()
    {
        var store = Store();
        var paused = TimerEntry.StartNew("paused", Now);
        paused.Pause(Now.AddSeconds(42.5));

        store.Update(timers => { timers.Add(paused); timers.Add(TimerEntry.StartNew("running", Now)); return true; });

        var timers = store.Read();
        timers.Get("paused").State.ShouldBe(TimerState.Inactive);
        timers.Get("paused").AccumulatedSeconds.ShouldBe(42.5);
        timers.Get("running").ResumedAt.ShouldBe(Now);
        timers.Get("running").Started.ShouldBe(Now);
    }

    [Fact]
    public void An_update_that_throws_leaves_the_file_as_it_was()
    {
        var store = Store();
        store.Update(timers => { timers.Add(TimerEntry.StartNew("keep", Now)); return true; });
        var before = File.ReadAllBytes(store.Path);

        Should.Throw<InvalidOperationException>(() => store.Update(timers => { timers.Clear(); throw new InvalidOperationException(); }));

        File.ReadAllBytes(store.Path).ShouldBe(before);
    }

    [Fact]
    public void An_update_that_says_nothing_changed_writes_nothing()
    {
        var store = Store();
        store.Update(timers => { timers.Add(TimerEntry.StartNew("keep", Now)); return true; });
        var before = File.ReadAllBytes(store.Path);

        store.Update(timers => { timers.Clear(); return false; });

        File.ReadAllBytes(store.Path).ShouldBe(before);
    }

    [Fact]
    public void A_file_that_is_not_json_is_an_error_that_names_the_file()
    {
        var store = Store();
        File.WriteAllText(store.Path, "{ nope");

        Should.Throw<InvalidDataException>(() => store.Read()).Message.ShouldContain(store.Path);
        Should.Throw<InvalidDataException>(() => store.Update(_ => true));
    }

    [Fact]
    public void An_empty_file_is_no_timers()
    {
        var store = Store();
        File.WriteAllText(store.Path, string.Empty);

        store.Read().ShouldBeEmpty();
    }

    [Fact]
    public async Task Updates_at_the_same_time_do_not_lose_each_others_changes()
    {
        var store = Store();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(() =>
            store.Update(timers => { timers.Add(TimerEntry.StartNew($"timer{i}", Now)); return true; }))));

        store.Read().Count.ShouldBe(20);
    }

    [Fact]
    public void Names_are_found_without_regard_to_case()
    {
        var timers = new TimerList([TimerEntry.StartNew("Build", Now)]);

        timers.Find("BUILD").ShouldNotBeNull();
        timers.Find("other").ShouldBeNull();
        timers.Remove("build").ShouldBeTrue();
        timers.ShouldBeEmpty();
        Should.Throw<KeyNotFoundException>(() => timers.Get("build")).Message.ShouldContain("'build' not found");
    }
}
