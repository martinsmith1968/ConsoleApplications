namespace PauseN.Configuration;

/// <summary>
/// The keyboard, as <see cref="PauseNCommand"/> uses it. A test replaces these, as a real pause waits for a key press
/// (and the console has no keyboard to ask when its input is redirected).
/// </summary>
internal static class Keyboard
{
    public static Func<bool> KeyAvailable { get; set; } = () => Console.KeyAvailable;

    /// <summary>Takes the pressed key off the keyboard, without showing it.</summary>
    public static Action ReadKey { get; set; } = () => Console.ReadKey(true);
}
