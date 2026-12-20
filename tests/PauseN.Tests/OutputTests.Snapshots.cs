using PauseN.Configuration;
using Snapshooter.Xunit3;

namespace PauseN.Tests;

/// <summary>
/// The keyboard is replaced (see <see cref="Keyboard"/>), as a real pause waits for a key press (or the timeout).
/// </summary>
public partial class OutputTests
{
    private sealed class FakeKeyboard : IDisposable
    {
        private readonly Func<bool> _keyAvailable = Keyboard.KeyAvailable;
        private readonly Action _readKey = Keyboard.ReadKey;

        public int Polls { get; private set; }

        public int KeysRead { get; private set; }

        /// <param name="pressedOnPoll">The poll (counting from 1) that finds a key waiting - or null for never.</param>
        public FakeKeyboard(int? pressedOnPoll)
        {
            Keyboard.KeyAvailable = () => ++Polls == pressedOnPoll;
            Keyboard.ReadKey = () => KeysRead++;
        }

        public void Dispose()
        {
            Keyboard.KeyAvailable = _keyAvailable;
            Keyboard.ReadKey = _readKey;
        }
    }

    [Fact]
    public async Task A_key_press_ends_the_pause_straight_away()
    {
        using var keyboard = new FakeKeyboard(pressedOnPoll: 1);

        var started = DateTime.UtcNow;
        var result = await Program.Main(["30", "-s", "10"]);

        result.ShouldBe(0, OutputText.ToString());
        (DateTime.UtcNow - started).ShouldBeLessThan(TimeSpan.FromSeconds(10));
        keyboard.KeysRead.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task The_keyboard_is_checked_every_sleep_until_a_key_is_pressed()
    {
        using var keyboard = new FakeKeyboard(pressedOnPoll: 4);

        var result = await Program.Main(["30", "-s", "10"]);

        result.ShouldBe(0, OutputText.ToString());
        keyboard.Polls.ShouldBe(4);
        keyboard.KeysRead.ShouldBe(1);
    }

    [Fact]
    public async Task With_no_key_press_it_waits_for_the_timeout()
    {
        using var keyboard = new FakeKeyboard(pressedOnPoll: null);

        var started = DateTime.UtcNow;
        var result = await Program.Main(["1", "-s", "50"]);
        var waited = DateTime.UtcNow - started;

        result.ShouldBe(0, OutputText.ToString());
        waited.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(900));
        keyboard.KeysRead.ShouldBe(0);
        keyboard.Polls.ShouldBeGreaterThan(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_timeout_of_nothing_does_not_wait_or_look_at_the_keyboard()
    {
        using var keyboard = new FakeKeyboard(pressedOnPoll: 1);

        var result = await Program.Main(["0", "-s", "0"]);

        result.ShouldBe(0, OutputText.ToString());
        keyboard.Polls.ShouldBe(0);
    }

    [Fact]
    public async Task The_text_can_be_changed_and_shows_the_timeout()
    {
        using var keyboard = new FakeKeyboard(pressedOnPoll: 1);

        var result = await Program.Main(["7", "-t", "Waiting [#TimeoutSeconds#] seconds - press a key"]);

        result.ShouldBe(0, OutputText.ToString());
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_sleep_longer_than_the_timeout_is_rejected()
    {
        var result = await Program.Main(["1", "-s", "5000"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }

    [Fact]
    public async Task A_non_numeric_timeout_is_rejected()
    {
        var result = await Program.Main(["soon"]);

        result.ShouldBe(1);
        Snapshot.Match(NormalisedOutput);
    }
}
