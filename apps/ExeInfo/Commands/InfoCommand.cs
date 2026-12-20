using System.ComponentModel;
using ConsoleApplications.Common.CommandLine;
using ExeInfo.Services;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ExeInfo.Commands;

[Description("Shows the details of Windows executables or DLLs")]
public sealed class InfoCommand : Command<InfoCommand.Settings>
{
    public sealed class Settings : CommonCommandSettings
    {
        [Description("The executables or DLLs to show the details of - the file name can include the wildcards * and ? (and ** for sub folders to any depth, in the folder part), to show every file that matches")]
        [CommandArgument(0, "<files>")]
        public string[] Files { get; set; } = [];

        [Description("The kind of information to show - can be given more than once, and is shown in the order given (Default: Basic and Sections)")]
        [CommandOption("-t|--InfoType", isRequired: false)]
        public InfoType[] InfoTypes { get; set; } = [];

        [Description("How to show the information: as tables to read, or as CSV, JSON or XML to use in other tools")]
        [CommandOption("-o|--OutputType", isRequired: false)]
        [DefaultValue(OutputType.Display)]
        public OutputType OutputType { get; set; } = OutputType.Display;

        /// <summary>The types asked for, each once and in the order given - or Basic and Sections if none were.</summary>
        public IReadOnlyList<InfoType> RequestedTypes => InfoTypes.Length == 0
            ? [InfoType.Basic, InfoType.Sections]
            : InfoTypes.Distinct().ToList();

        /// <summary>
        /// Whether the output says which file each part is about - when more than one file was asked for, or a wildcard was
        /// used (whatever it matches, so that the output has the same layout however many files there happen to be).
        /// </summary>
        public bool IncludeFileName => Files.Length > 1 || Files.Any(FileMatcher.HasWildcard);

        public override ValidationResult Validate()
        {
            if (Files.Length == 0)
                return ValidationResult.Error("At least one file must be given");

            var result = FileMatcher.MatchAll(Files);

            return result.Error is not null
                ? ValidationResult.Error(result.Error)
                : base.Validate();
        }
    }

    public static IList<string[]> GetExamples()
    {
        return new List<string[]>
        {
            { [ "app.exe" ] },
            { [ "app.exe", "-t", "Imports" ] },
            { [ "kernel32.dll", "-t", "Basic", "-t", "Exports", "-t", "Hashes" ] },
            { [ "bin\\*.dll", "-t", "Imports", "-o", "Csv" ] },
            { [ "bin\\**\\*.dll", "-t", "Basic", "-o", "Xml" ] },
        };
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var files = FileMatcher.MatchAll(settings.Files).Files;
        var includeFileName = settings.IncludeFileName;

        var reports = new List<FileReport>();
        var anyFailed = false;
        var first = true;

        // Each file in turn - the tables are shown as they are read, but CSV, JSON and XML need all of them before they can be written
        foreach (var file in files)
        {
            FileReport report;
            try
            {
                var exeFile = ExeFile.Open(file.FullPath);

                report = new FileReport(file.DisplayPath, settings.RequestedTypes.SelectMany(exeFile.GetTables).ToList());
            }
            catch (BadImageFormatException)
            {
                WriteError($"Not a Windows executable or DLL (not a valid Portable Executable file): {file.DisplayPath}");
                anyFailed = true;
                continue;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                WriteError($"{ex.Message} ({file.DisplayPath})");
                anyFailed = true;
                continue;
            }

            reports.Add(report);

            if (settings.OutputType == OutputType.Display)
                WriteDisplay(report, includeFileName, ref first);
        }

        if (reports.Count > 0)
        {
            if (settings.OutputType == OutputType.Csv)
                Console.Out.Write(CsvRenderer.ToCsv(reports, includeFileName));
            else if (settings.OutputType == OutputType.Json)
                Console.Out.Write(JsonRenderer.ToJson(reports));
            else if (settings.OutputType == OutputType.Xml)
                Console.Out.Write(XmlRenderer.ToXml(reports));
        }

        return anyFailed ? 1 : 0;
    }

    private static void WriteDisplay(FileReport report, bool includeFileName, ref bool first)
    {
        if (!first)
            AnsiConsole.WriteLine();

        first = false;

        if (includeFileName)
        {
            InfoRenderer.WriteFileHeading(report.FileName);
            AnsiConsole.WriteLine();
        }

        var firstTable = true;
        foreach (var table in report.Tables)
        {
            if (!firstTable)
                AnsiConsole.WriteLine();

            InfoRenderer.Write(table);
            firstTable = false;
        }
    }

    /// <summary>Errors go to the error stream, so they never get mixed into the output (which may be CSV or JSON on its way to another tool).</summary>
    private static void WriteError(string message) => Console.Error.WriteLine($"ERROR: {message}");
}
