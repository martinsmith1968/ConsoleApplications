using DotMake.CommandLine;

namespace DotMake.CommandLine.Spike.SingleCommand.Configuration;

[CliCommand(Description = "A single command app")]
internal class Arguments
{
    [CliArgument(Description = "A required positional argument.", Required = true, Arity = CliArgumentArity.OneOrMore)]
    public string[] Name { get; set; } = [];

    [CliOption(Alias = "-d", Description = "An argument that can only be supplied by name.")]
    public DateTime BirthDate { get; set; }

    [CliOption(Alias = "-o", Description = "A switch argument, which doesn't require a value.")]
    public bool SwitchOn { get; set; }

    [CliOption(Alias = "-f", Description = "A switch argument, which doesn't require a value.")]
    public bool SwitchOff { get; set; } = true;

    public int Run()
    {
        foreach (var name in Name)
        {
            Console.Out.WriteLine($"Name: {name}, BirthDate: {BirthDate:o}, SwitchOn: {SwitchOn}, SwitchOff: {SwitchOff}");
        }

        return 0;
    }
}
