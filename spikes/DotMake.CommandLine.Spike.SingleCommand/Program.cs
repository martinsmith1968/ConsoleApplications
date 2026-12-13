using DotMake.CommandLine;
using DotMake.CommandLine.Spike.SingleCommand.Configuration;

namespace DotMake.CommandLine.Spike.SingleCommand;

internal class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            return await Cli.RunAsync<Arguments>(args);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"ERROR: {ex.Message}");
            return 1;
        }
    }
}
