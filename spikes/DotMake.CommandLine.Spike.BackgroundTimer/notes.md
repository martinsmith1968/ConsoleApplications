# BackgroundTimer on DotMake.CommandLine

A port of `apps/BackgroundTimer` - a **multi command** app, eight commands - from Spectre.Console.Cli to
DotMake.CommandLine 3.8.0.

The app's own logic (`Services`, `TimerOutput`, and `Csv` from `ConsoleApplications.Common`) is linked from the
real app rather than copied, so the only thing that differs is the command line layer. `AssemblyName` is
`BackgroundTimer`, so `help-output.txt` can be read against `.docs/HelpText/BackgroundTimer*.About.txt`.

See `../DotMake.CommandLine.Spike.BannerText/notes.md` for the single-command findings (headings, defaults,
enum values, examples, `.options` files - all the same here), and `../../CommandLineLibraries.md` for the
overall verdict. This file covers what only shows up with subcommands.

## What the migration looked like

- **Each command is one class** - `[CliCommand]` on the class, options as properties, `Run()` - instead of
  `Command<Settings>` plus a nested `Settings`. Eight files in, eight files out.
- **The root command is a new class** (`BackgroundTimerCommand`) that holds the app's description and lists the
  subcommands. It has no `Run` method, so running the app with no arguments prints its help.
- **`Program.cs` registers nothing.** The source generator finds the commands, so the eight
  `config.AddCustomCommandWithExtensions<T>()` calls go away - and with them `ConfiguratorExtensions`,
  `ICustomCommand.GetCommandName()` and `CommonCommandApp.RegisterCommand`.
- **Shared options port as plain inheritance.** `TimerSettings` / `NamedTimerSettings` stay as abstract base
  classes with `[CliOption]` / `[CliArgument]` properties on them, and the generator picks them up. (DotMake
  also has `[CliOption(Recursive = true)]` for an option declared once on the root and applied to every
  subcommand, which Spectre has no answer to at all.)
- **Command names need stating.** `Name = "start"` etc. is explicit here because the casing convention is one
  setting for commands *and* options: the app wants PascalCase option names (`--VerboseOutput`) and lowercase
  command names, and only one of those can be automatic. Left to itself, `ListCommand` came out as `List`
  (the `Command` suffix is dropped, then the convention is applied).
- **Command order needs stating too** - see below.
- `ICustomCommand.GetExamples()` becomes a `[CliExamples]` attribute on the command, read by the help builder
  in `DotMake.CommandLine.Spike.Common`. `GetNotes()` would go the same way; it is not used by this app.

## Help output

### Command listing order

`Parent = typeof(BackgroundTimerCommand)` on each command works, but the help then lists them
**alphabetically** - cancel, elapsed, list, pause, purge, resume, start, stop - not in the order the app
registers them. `Order` on `[CliCommand]` made no difference to this.

Listing them as `Children` on the root command instead fixes it, and reads much like the old `Program.cs`:

```csharp
[CliCommand(..., Children = [typeof(ListCommand), typeof(StartCommand), typeof(StopCommand), ...])]
public class BackgroundTimerCommand;
```

### Against the Spectre output

Root help, same: header, copyright, description, the eight commands with their descriptions, `-?`/`-h`/
`--help`, and (with the `-!` alias added in `Program.cs`) `-!`/`--version`.

Root help, different:

- Usage reads `BackgroundTimer [command] [options]`, where Spectre writes `BackgroundTimer [OPTIONS] <COMMAND>`.
- `EXAMPLES` is written by `DotMake.CommandLine.Spike.Common` rather than the library. All 17 examples the
  commands contribute come out in the same order as Spectre's, and each command's own help now shows its own
  examples as well - which Spectre cannot do, as `config.AddExample` only ever reaches the root.
- The required argument of a command is not shown next to it: `start` here, `start <name>` in Spectre's
  (`CommonHelpProvider.GetCommands` appends it).

Command help, different:

- The description is a one-line synopsis prefixed with the command name - `start: Start a named Stopwatch` -
  where Spectre writes a `DESCRIPTION:` section.
- **Inherited options come last.** `--df` and `-v` are listed after the command's own `-f` and `-q`; Spectre
  lists the base class's options first. `Order` would settle it per option.
- No `OPTIONS FILES` footer, and no `-@` / `-$` options, there being no `.options` files.

Command **aliases** are listed natively: adding `Aliases = ["ls"]` to `list` showed `ls, list  List all the
Stopwatches` in the help, and the alias worked. That is the other half of why
`CommonHelpProvider.GetCommands` was cloned from Spectre, which drops them silently.

## Features

Found here, beyond the single-command spike:

- **Mutually exclusive required groups.** `purge` has to be given exactly one of `-d` / `-H`, which the
  Spectre version checks by hand in `Settings.Validate()`. Declaring `RequiredGroups = ["Age"]` on the command
  and `Group = "Age"` on both options covers it, and the messages are better than ours:

  ```text
  > BackgroundTimer purge
  You must specify exactly one option in required group 'Age': -d|--Days, -H|--Hours

  > BackgroundTimer purge -d 1 -H 1
  Options in required group 'Age' are mutually exclusive. You must specify exactly one of: -d|--Days, -H|--Hours
  ```

  The help marks them `[Group: 'Age', required]`. The remaining checks (`Days must be 0 or greater`) have no
  declarative form and stay in `Run()`.
- **Case sensitive short names.** `-H` for `--Hours` coexists with `-h` for help, as it does under Spectre
  (which is why the option is `-H` and not `-h` in the first place).
- **`-v` is free** once `ShortFormAutoGenerate = None` is set - the built-in version option takes `-v` only
  when short forms are being generated, so `-v` for `--VerboseOutput` ports across.

## Traps

- **A nullable reference option is required unless you say otherwise.** `public string? DataFileName { get;
  set; }` came out as `[required]`, and `BackgroundTimer start demo` failed with "Option '--DataFileName' is
  required." Adding `= null;` does **not** help - only `[CliOption(Required = false)]` does. Nullable *value*
  types (`int? Days`, `TimerState? State`) are optional as expected. Every `string?` option in the app needed
  `Required = false` adding.
- **The docs script would need work.** `.scripts/PopulateHelpText.ps1` decides it has found help text by
  looking for `USAGE:` (DotMake writes `USAGE`, or `Usage:` untouched) and finds each command under
  `COMMANDS:` by its indent. (The indent half of that has since been fixed - the script now takes it from the
  first line of the section - leaving only `USAGE:`.)
