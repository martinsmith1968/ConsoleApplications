namespace ConsoleApplications.Common.Converters;

/// <summary>
/// A command line value that isn't acceptable, with a message that says why on its own (e.g. listing the valid values).
/// <see cref="CommandLine.CommonCommandApp.GetErrorMessage"/> shows it in place of Spectre's generic
/// "Failed to convert 'x' to Nullable`1." wrapper.
/// </summary>
public sealed class InvalidArgumentValueException(string message) : ArgumentException(message);
