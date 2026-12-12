using ConsoleApplications.Common.CommandLine;
using Shouldly;
using Spectre.Console;

namespace ConsoleApplications.Common.Tests.CommandLine;

public sealed class DisplayErrorTests
{
    [Theory]
    [InlineData("Key not found: plain")]
    [InlineData("Invalid value 'x'. Values: [Basic, Imports]")]
    [InlineData("A [bold]tag-like[/] message")]
    [InlineData("Unbalanced [ bracket")]
    public void DisplayError_writes_the_message_as_it_is_even_if_it_looks_like_markup(string message)
    {
        var writer = new StringWriter();
        var original = AnsiConsole.Console;

        try
        {
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Out = new AnsiConsoleOutput(writer)
            });

            CommonCommandApp.DisplayError(message);
        }
        finally
        {
            AnsiConsole.Console = original;
        }

        writer.ToString().Trim().ShouldBe($"ERROR: {message}");
    }
}
