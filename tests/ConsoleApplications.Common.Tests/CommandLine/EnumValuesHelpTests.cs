using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using Shouldly;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ConsoleApplications.Common.Tests.CommandLine;

/// <summary>
/// The values of an enum parameter are shown inline against its description when there are few enough to read
/// there, and in a VALUES section of their own when there aren't (<see cref="Environment.SpecialFolder"/> runs
/// to 47 values and 657 characters, which would bury the description it was appended to).
/// </summary>
public sealed class EnumValuesHelpTests
{
    public enum Size
    {
        Small,
        Medium,
        Large,
    }

    private sealed class ShortEnumCommand : Command<ShortEnumCommand.Settings>
    {
        public sealed class Settings : CommandSettings
        {
            [Description("How big")]
            [CommandArgument(0, "<size>")]
            public Size Size { get; set; }

            [Description("How big, optionally")]
            [CommandOption("-s|--size")]
            public Size? AlsoSize { get; set; }
        }

        public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken) => 0;
    }

    private sealed class LongEnumCommand : Command<LongEnumCommand.Settings>
    {
        public sealed class Settings : CommandSettings
        {
            [Description("The Special Folder to show")]
            [CommandArgument(0, "[name]")]
            public Environment.SpecialFolder? Name { get; set; }
        }

        public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken) => 0;
    }

    private static async Task<string> Help<TCommand>()
        where TCommand : class, ICommand
    {
        var writer = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(writer),
        });
        console.Profile.Width = CommonCommandApp.RedirectedOutputWidth;

        var app = new CommandApp<TCommand>();
        app.Configure(config =>
        {
            CommonCommandApp.Configure(config, console);
        });

        await app.RunAsync(["--help"]);

        return writer.ToString();
    }

    private static async Task<string> HelpWithStaleAnsiConsole()
    {
        var ansiWriter = new StringWriter();
        var ansiConsole = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Yes,
            ColorSystem = ColorSystemSupport.Standard,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(ansiWriter),
        });

        var writer = new StringWriter();
        var plainConsole = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
            Out = new AnsiConsoleOutput(writer),
        });
        plainConsole.Profile.Width = CommonCommandApp.RedirectedOutputWidth;

        var app = new CommandApp();
        app.Configure(config =>
        {
            config.AddCommand<ShortEnumCommand>("sample");
            config.ConfigureConsole(ansiConsole);
            CommonCommandApp.Configure(config, plainConsole);
        });

        await app.RunAsync(["sample", "--help"]);

        return writer.ToString();
    }

    /// <summary>The section only appears when something needs it.</summary>
    [Fact]
    public async Task Explicit_console_replaces_a_stale_ansi_console()
    {
        var help = await HelpWithStaleAnsiConsole();

        help.ShouldContain("Usage:");
        help.ShouldNotContain("\u001b[");
    }

    [Fact]
    public async Task A_short_enum_argument_lists_its_values_inline()
    {
        var help = await Help<ShortEnumCommand>();

        help.ShouldContain("<size>    How big. Values: Small, Medium, Large");

        // Case sensitively - the inline "Values:" would match the section header otherwise
        help.ShouldNotContain("VALUES:", Case.Sensitive);
    }

    [Fact]
    public async Task A_short_enum_option_still_lists_its_values_inline()
    {
        var help = await Help<ShortEnumCommand>();

        help.ShouldContain("How big, optionally. Values: Small, Medium, Large");
    }

    [Fact]
    public async Task A_long_enum_argument_lists_its_values_in_a_section_of_their_own()
    {
        var help = await Help<LongEnumCommand>();

        // The description keeps the argument's row to itself
        help.ShouldContain("[name]    The Special Folder to show");
        help.ShouldNotContain("The Special Folder to show. Values:");

        help.ShouldContain("VALUES:");
        help.ShouldContain("Desktop, Programs, MyDocuments");
        help.ShouldContain("CDBurning");
    }

    /// <summary>The values are the ones that can actually be passed, so the "Unknown" sentinel is left out.</summary>
    [Fact]
    public async Task The_Unknown_sentinel_is_not_offered_as_a_value()
    {
        (await Help<LongEnumCommand>()).ShouldNotContain("Unknown");
    }
}
