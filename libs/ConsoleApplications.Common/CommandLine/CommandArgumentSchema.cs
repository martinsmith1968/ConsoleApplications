using System.Reflection;
using Spectre.Console.Cli;

namespace ConsoleApplications.Common.CommandLine;

/// <summary>
/// The parts of a command's definition the arguments file expander needs to know about:
/// the command's name (null for a single / default command app) and which options are flags
/// (i.e. don't consume a following value).
/// </summary>
public sealed class CommandArgumentSchema
{
    public string? Name { get; }
    public IReadOnlySet<string> FlagOptions { get; }

    public CommandArgumentSchema(string? name, IEnumerable<string>? flagOptions = null)
    {
        Name = name;
        FlagOptions = new HashSet<string>(flagOptions ?? [], StringComparer.Ordinal);
    }

    /// <summary>
    /// Builds a schema by reflecting over the settings type of a command, picking out the
    /// <see cref="CommandOptionAttribute"/>s on <c>bool</c> / <see cref="IFlagValue"/> properties.
    /// </summary>
    public static CommandArgumentSchema ForCommandType(string? name, Type commandType)
    {
        var settingsType = commandType.GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>))?
            .GetGenericArguments()[0];

        var flags = new List<string>();

        if (settingsType is not null)
        {
            foreach (var property in settingsType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var attribute = property.GetCustomAttribute<CommandOptionAttribute>();
                if (attribute is null)
                    continue;

                var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                // A bool option declared with a value name (e.g. "--x <VALUE>") takes a value, so isn't a flag
                var isFlag = (type == typeof(bool) && attribute.ValueName is null) || typeof(IFlagValue).IsAssignableFrom(type);
                if (isFlag)
                {
                    flags.AddRange(attribute.ShortNames);
                    flags.AddRange(attribute.LongNames);
                }
            }
        }

        return new CommandArgumentSchema(name, flags);
    }
}
