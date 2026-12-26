using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using ConsoleApplications.Common.Interfaces;
using Spectre.Console;
using Spectre.Console.Cli;

// ReSharper disable InconsistentNaming

namespace PauseN.Configuration;

public sealed class PauseNCommand : Command<PauseNCommand.Settings>, ICustomCommand
{
    public static string GetCommandName() => CommonCommandApp.DeriveCommandName<PauseNCommand>();

    public sealed class Settings : CommonCommandSettings
    {
        public const string PlaceHolder_TimeoutSeconds = "[#TimeoutSeconds#]";

        [Description("How long to wait (in seconds) before continuing")]
        [CommandArgument(0, "[seconds]")]
        [DefaultValue(10)]
        public int TimeoutSeconds { get; set; }

        [Description("The text to display")]
        [CommandOption("-t|--text", isRequired: false)]
        [DefaultValue($"Press any key to continue (or wait {PlaceHolder_TimeoutSeconds} seconds) . . .")]
        public string Text { get; set; } = "";

        [Description("How long to wait (in milliseconds) between keypress checks")]
        [CommandOption("-s|--sleep", isRequired: false)]
        [DefaultValue(100)]
        public int SleepMilliseconds { get; set; }

        public override ValidationResult Validate()
        {
            if (TimeSpan.FromMilliseconds(SleepMilliseconds) > TimeSpan.FromSeconds(TimeoutSeconds))
                return ValidationResult.Error($"{nameof(SleepMilliseconds)} exceeds permitted value - is greater than {nameof(TimeoutSeconds)}");

            return ValidationResult.Success();
        }

        public string DisplayText => Text
            .Replace(PlaceHolder_TimeoutSeconds, TimeoutSeconds.ToString());
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "" ] },
            { [ "5" ] },
            { [ "10", "-t", $"\"Pausing for {Settings.PlaceHolder_TimeoutSeconds} seconds...\"" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        Console.Out.Write(settings.DisplayText);

        var timeoutDate = DateTime.UtcNow.AddSeconds(settings.TimeoutSeconds);

        while (DateTime.UtcNow < timeoutDate)
        {
            if (Keyboard.KeyAvailable())
            {
                Keyboard.ReadKey();
                break;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(settings.SleepMilliseconds));
        }

        Console.Out.WriteLine();

        return 0;
    }
}
