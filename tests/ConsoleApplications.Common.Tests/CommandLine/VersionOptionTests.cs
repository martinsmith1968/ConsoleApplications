using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using Shouldly;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ConsoleApplications.Common.Tests.CommandLine;

/// <summary>
/// Runs real command lines through Spectre (not just the argument expander), so that anything the expander
/// produces that Spectre doesn't accept is caught. Spectre only honours --version as the first argument, for example.
/// </summary>
public sealed class VersionOptionTests
{
    private sealed class SampleCommand : Command<SampleCommand.Settings>
    {
        public sealed class Settings : CommonCommandSettings
        {
            [CommandArgument(0, "<text>")]
            public string Text { get; set; } = string.Empty;

            [Description("A value option")]
            [CommandOption("-n|--number")]
            public int Number { get; set; }

            [Description("A flag")]
            [CommandOption("-u|--upper")]
            public bool Upper { get; set; }
        }

        public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken) => 42;
    }

    private static async Task<(int ExitCode, string Output)> Run(string[] args, bool multiCommand)
    {
        var writer = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(writer) });

        ICommandApp app;
        string[] expanded;

        if (multiCommand)
        {
            app = new CommandApp();
            app.Configure(config =>
            {
                config.AddCommand<SampleCommand>("sample");
                config.ConfigureConsole(console);
                CommonCommandApp.Configure(config);
            });
            CommonCommandApp.RegisterCommand("sample", typeof(SampleCommand));
            expanded = CommonCommandApp.ExpandArguments(args);
        }
        else
        {
            app = new CommandApp<SampleCommand>();
            app.Configure(config =>
            {
                config.ConfigureConsole(console);
                CommonCommandApp.Configure(config);
            });
            expanded = CommonCommandApp.ExpandArguments<SampleCommand>(args);
        }

        var exitCode = await app.RunAsync(expanded);

        return (exitCode, writer.ToString());
    }

    [Theory]
    [InlineData("-!")]
    [InlineData("hello", "-!")]
    [InlineData("hello", "-n", "5", "-!")]
    [InlineData("hello", "-u", "-!")]
    [InlineData("hello", "-u-", "-!")]
    [InlineData("-!", "hello")]
    [InlineData("hello", "--version")]
    public async Task Version_works_wherever_it_is_on_a_single_command_line(params string[] args)
    {
        var (exitCode, output) = await Run(args, multiCommand: false);

        exitCode.ShouldBe(0, output);
        output.Trim().ShouldBe(CommonCommandApp.GetApplicationVersion());
    }

    [Theory]
    [InlineData("-!")]
    [InlineData("sample", "-!")]
    [InlineData("sample", "hello", "-!")]
    [InlineData("sample", "hello", "-n", "5", "-u", "-!")]
    [InlineData("sample", "hello", "--version")]
    public async Task Version_works_wherever_it_is_on_a_multi_command_line(params string[] args)
    {
        var (exitCode, output) = await Run(args, multiCommand: true);

        exitCode.ShouldBe(0, output);
        output.Trim().ShouldBe(CommonCommandApp.GetApplicationVersion());
    }

    [Fact]
    public async Task A_normal_command_line_still_runs_the_command()
    {
        (await Run(["hello", "-u-", "-n", "5"], multiCommand: false)).ExitCode.ShouldBe(42);
    }
}
