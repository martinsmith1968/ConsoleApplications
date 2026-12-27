# BackgroundTimer on System.CommandLine

A port of `apps/BackgroundTimer` - a **multi command** app, eight commands - from Spectre.Console.Cli to
System.CommandLine 3.0.1.

The app's own logic (`Services`, `TimerOutput`, and `Csv` from `ConsoleApplications.Common`) is linked from the
real app rather than copied, so the only thing that differs is the command line layer. `AssemblyName` is
`BackgroundTimer`, so `help-output.txt` can be read against `.docs/HelpText/BackgroundTimer*.About.txt`.

See `../System.CommandLine.Spike.BannerText/notes.md` for the single-command findings - the internal help API,
the headings, the alias ordering, the defaults, the enum values and the `.options` files are all the same here
- and `../../CommandLineLibraries.md` for the overall verdict. This file covers what only shows up with
subcommands.

## What the migration looked like

- **Each command is one class** - a `Command` subclass that adds its options in its constructor and calls
  `SetAction` - instead of a `Command<Settings>` plus a nested `Settings`. Eight files in, eight files out.
- **The root command is a new class** (`BackgroundTimerCommand`) that holds the app's description and adds the
  subcommands. It has no action, so running the app with no arguments shows its help (with one line of help
  from `AppRunner` - see Traps).
- **`Program.cs` registers nothing**, because the root command's constructor does. The eight
  `config.AddCustomCommandWithExtensions<T>()` calls go away, and with them `ConfiguratorExtensions`,
  `ICustomCommand.GetCommandName()` and `CommonCommandApp.RegisterCommand`.
- **Shared options are shared objects, not inherited properties.** `TimerSettings` becomes `TimerCommand`, an
  abstract base *command* that owns the `--df` and `-v` `Option<T>` instances and adds them in its constructor.
  One `Option` instance belonging to several commands is fine - `Symbol.Parents` is a collection. This also
  fixes the ordering for free: they are added first, so the help lists them before the command's own options,
  as Spectre does and DotMake did not.
- **Command names and order are just what is written**, with no convention in the way. `new
  StartCommand() : base("start", ...)` - DotMake needed `Name = "start"` on every command because one casing
  convention governed commands and options together, and then needed `Children` on the root to stop the help
  sorting them alphabetically. Here `Add` order is listing order.
- **`Name` is taken.** `Symbol.Name` is the command's own name, so the argument holding the Stopwatch name is
  `TimerNameArgument`.
- `ICustomCommand.GetExamples()` becomes an `Examples` property on the command object, read by
  `AppHelpAction`. There are no attributes, so there is nowhere else to put them.

## Help output

### Against the Spectre output

Root help, same: the header, the copyright, the description, the eight commands **in registration order**,
`-?`/`-h`/`--help`, `-!`/`--version`, and all 17 example lines in the same order.

Root help, same as Spectre where DotMake differed:

- **The required argument is shown next to each command** - `start <name>`, not bare `start`.
  `CommonHelpProvider.GetCommands` exists partly to add that back for Spectre; DotMake could not do it at all.
- **Commands are listed in the order they were added**, with no `Children` list needed.

Root help, different:

- Usage reads `BackgroundTimer [command] [options]`, where Spectre writes `BackgroundTimer [OPTIONS] <COMMAND>`.
- `Options:` is listed before `Commands:`; Spectre writes `COMMANDS:` first.

Command help, same as Spectre where DotMake differed:

- **A `Description:` section**, rather than DotMake's one-line `start: Start a named Stopwatch` synopsis.
- **Inherited options come first** - `--df` and `-v` before the command's own `-f` and `-q`.
- **Each command's own examples are shown**, which Spectre cannot do (`config.AddExample` only ever reaches the
  root). The root still shows all of them, as Spectre's does.

Command help, different:

- No `OPTIONS FILES` footer, and no `-@` / `-$` options, there being no `.options` files.
- No `+/-` suffix on flag options (`-v, --VerboseOutput` where Spectre writes `-v, --VerboseOutput +/-`).

**Command aliases are listed natively**: `list.Aliases.Add("ls")` shows `list, ls  List all the Stopwatches`
in the help, and the alias works. Verified separately. That is the other half of why
`CommonHelpProvider.GetCommands` was cloned from Spectre, which drops them silently.

## Features

Found here, beyond the single-command spike:

- **`Command.Validators` carries everything the app validates by hand**, and it runs as part of parsing:

  ```text
  > BackgroundTimer purge
  ERROR: One of Days or Hours must be given

  > BackgroundTimer purge -d 1 -H 1
  ERROR: Only one of Days or Hours can be given

  > BackgroundTimer list -o Custom
  ERROR: CustomFormat is required for the output type Custom
  ```

  These are the app's own messages, unchanged from the Spectre version.
- **Case sensitive short names.** `-H` for `--Hours` coexists with `-h` for help, as it does under Spectre.
- **`-v` is free** for `--VerboseOutput` - nothing generates short forms, so there is nothing competing for it.
- **Response files** (`@file`) work on a subcommand: `BackgroundTimer purge @purge.rsp` behaves as the real app
  does.

Missing, against what this app uses today:

- **No mutually exclusive required groups.** DotMake's `RequiredGroups = ["Age"]` has no counterpart, so
  `purge`'s "exactly one of `-d` / `-H`" stays hand-written in `Validators` - exactly as it is under Spectre -
  and nothing in the help says the rule exists. DotMake both enforced it and marked it `[Group: 'Age',
  required]`. This is the one place DotMake comes out ahead of System.CommandLine outright.

## Traps

- **No arguments at all is a parse error, not help.** `BackgroundTimer` on its own produces "Required command
  was not provided." where both Spectre and DotMake print the help and exit 0. `AppRunner` special-cases it:
  no arguments plus a parse error plus subcommands means parse `--help` instead.
- **An unknown command reports two errors**, not one:

  ```text
  > BackgroundTimer wibble
  ERROR: Required command was not provided.
  ERROR: Unrecognized command or argument 'wibble'.
  ```

  Spectre says `ERROR: Unknown command 'wibble'.` and nothing else. The first line would need filtering out to
  match, which means knowing the message text.
- **`EnableDefaultExceptionHandler` must be turned off** for `BackgroundTimer elapsed nope` to print
  `ERROR: Stopwatch 'nope' not found` rather than a four-frame stack trace. It is on by default, and it swallows
  the exception before `Program.cs` sees it.
- **The docs script would need work**, as it would for DotMake: `.scripts/PopulateHelpText.ps1` looks for
  `USAGE:` to decide it has found help text (System.CommandLine writes `Usage:`, and the casing cannot be
  changed). It used to find each command under `COMMANDS:` by its 4-space indent as well; it now takes the
  indent from the first line of the section, so only the `USAGE:` half is still a problem.
