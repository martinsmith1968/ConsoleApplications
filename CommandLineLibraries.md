# Command-Line Parsing Library Usage

Tracks which command-line parsing library each app uses, as part of the effort to standardize all apps on Spectre.Console.Cli.

## Spectre.Console.Cli

- BackgroundTimer
- BannerText
- Calendar
- FigLetText
- GUIDGenerator
- IniFileHandler
- PauseN
- PrintFormat
- SpecialFolders
- Toaster
- TomlFileHandler
- VarList

Every app is now on Spectre.Console.Cli.

## DotMake.CommandLine

> **Decision (2026-12-27): staying with Spectre.Console.Cli for now.**
> What follows is the technical comparison, and on those grounds DotMake does come out ahead - but the move
> was not taken. The spikes under `spikes/` are the record of what it would involve, not work in progress.
> `TODO.md` carries the cost of revisiting it.


Evaluated by porting one app of each shape, in full, under `spikes\` - the app logic is linked from the real
app, so only the command line layer differs:

| Spike | Ports | Notes |
|---|---|---|
| `DotMake.CommandLine.Spike.BannerText` | `apps\BannerText` - single command | [notes.md](spikes/DotMake.CommandLine.Spike.BannerText/notes.md) |
| `DotMake.CommandLine.Spike.BackgroundTimer` | `apps\BackgroundTimer` - eight commands | [notes.md](spikes/DotMake.CommandLine.Spike.BackgroundTimer/notes.md) |
| `DotMake.CommandLine.Spike.SingleCommand` | nothing - a bare first look | [notes.md](spikes/DotMake.CommandLine.Spike.SingleCommand/notes.md) |
| `DotMake.CommandLine.Spike.Common` | the `EXAMPLES` section the library has no equivalent of | shared by the two app ports |

Each spike's `help-output.txt` holds its help text, to read against `.docs\HelpText\<App>*.About.txt`.

### What it does for us that Spectre needed code for

`CommonHelpProvider` is 625 lines, most of them written to fix Spectre's help. DotMake gives, out of the box:

- Every alias of an option, and every alias of a command, listed in the help (Spectre shows only the first of
  each, which is why `GetOptions` and `GetCommands` are cloned).
- Default values shown, taken from the property initialiser rather than a `[DefaultValue]` attribute that has
  to agree with it.
- The values of an enum option shown, and suggested back ("Did you mean one of the following?") on a bad value.
- Mutually exclusive required option groups (`RequiredGroups`), which several apps check by hand today.
- An option declared once and applied to every subcommand (`Recursive`), which Spectre cannot do at all.
- Response files (`@file`), on by default.
- Help and error output written to plain `TextWriter`s (`CliSettings.Output` / `Error`), instead of the
  `AnsiConsole` / `Console.SetOut` juggling in `BaseOutputTest`.
- A command per class, rather than a `Command<Settings>` and a nested `Settings`; and no registration code,
  so `ConfiguratorExtensions`, `ICustomCommand.GetCommandName()` and `CommonCommandApp.RegisterCommand` would
  all go.

### What it has no answer for

- **Examples** - but the help is extensible enough to add them back, and both spikes do. See
  "Writing the missing sections ourselves" below.
- **A validation hook.** No `Settings.Validate()`. Declarative validation covers files, directories, paths,
  URIs and a regex, but nothing numeric and nothing comparing two options - so those checks move into `Run()`,
  after parsing rather than as part of it.
- **`.options` files.** `ArgumentsFileExpander` (300 lines) would carry over, but `CommandArgumentSchema`
  reads Spectre's attributes to learn which options take a value, so it needs reworking; and the
  `OPTIONS FILES` footer, `-@` / `-$` and the `+`/`-` flag suffixes are all ours to keep.
- **`NOTES:`**, and the `{Now:yyyy}` expansion in the copyright line - both `CommonHelpProvider`'s doing, and
  both reachable the same way as `EXAMPLES` (the synopsis section writer, which is virtual, writes the
  copyright line).
- **`[TypeConverter]` / `AlternateSpellingEnumConverter`** (FigLetText, SpecialFolders, Toaster): nothing
  found for it, untested.

### Writing the missing sections ourselves

DotMake's help is a *layout* - an ordered list of section writers - and `CliHelpBuilder.GetLayout` is virtual,
so a section can be appended to it. `spikes\DotMake.CommandLine.Spike.Common` (224 lines) is what that takes
for `EXAMPLES`:

- `[CliExamples("-o Csv", "-s Elapsed -r")]` on the command class, in place of `ICustomCommand.GetExamples()`.
  Each example is only what follows the command, so it cannot go stale when a command is renamed.
- `ExamplesHelpBuilder : CliHelpBuilder` overrides `GetLayout` to append its own `WriteExamplesSection`, which
  writes its heading through `Theme.HeadingCasing` / `HeadingStyle` so it matches the built-in sections.
- `parser.WithExamples(theme)` installs it. There is no setting for this, but `Cli.GetParser` hands over the
  `System.CommandLine` parser before it runs, and the help option's `CustomHelpAction.Builder` is public and
  settable - that is the one seam it needs.

The output is the same 17 example lines as Spectre's, in the same order - and each command's own help now also
shows its own examples, which Spectre cannot do at all (`config.AddExample` only ever reaches the root).

So "no examples" is a fixed cost rather than a blocker - 224 lines of our own, against nothing today, as
Spectre's `config.AddExample` and its help provider cover it between them. Set against the ~400 lines of
`CommonHelpProvider` that DotMake makes unnecessary, it still comes out ahead.

### Help output: what changes

Headings become `USAGE` / `OPTIONS` (uppercase is themeable, but the colon cannot be kept - `HeadingCasing`
runs the heading through the symbol name casing convention, which drops punctuation). Defaults are inline
rather than in a column, enum values sit in the value placeholder and are sorted alphabetically rather than
left in declaration order, and nothing is wrapped when output is redirected. The 2 space indentation used to
differ from Spectre's 4; it no longer does, Spectre's having since been reduced to 2 as well
(`CommonHelpProvider.IndentSize`).

A command's own options are listed before the ones it inherits (Spectre does the reverse), and subcommands are
listed alphabetically unless the root command names them in order via `Children`.

The enum values going in the placeholder also means there is no equivalent of the `VALUES:` section, which
exists because SpecialFolders' `[name]` runs to 47 values and 657 characters - as a
`<AdminTools|ApplicationData|...>` placeholder that would be unreadable, so that section would have to be
written ourselves too (the same way as `EXAMPLES`), or those options given a `HelpName`.

`.scripts\PopulateHelpText.ps1` would need changing either way: it decides it has found help text by looking
for `USAGE:`. (It used to pick commands out of the `COMMANDS:` section by their 4-space indent too; it now
takes the indent from the first line of the section, so that part no longer cares.)

### Traps found

- A nullable **reference** typed option (`string? DataFileName`) is **required** unless it says
  `[CliOption(Required = false)]`. An `= null` initialiser does not help. Nullable *value* types are optional
  as expected.
- `--version` prints the full informational version, `+commit` metadata and all, where the apps strip it.
- The built-in version option takes `-v` unless `ShortFormAutoGenerate = CliNameAutoGenerate.None` - which is
  wanted anyway where the short forms are hand-picked (`--hlc`, `--tpgs`) rather than initials.
- One casing convention governs commands *and* options, so lowercase command names alongside PascalCase option
  names means naming the commands explicitly.
- `Order` on `[CliCommand]` did not affect the order commands are listed in; `Children` on the root did.

## System.CommandLine

> **Technical verdict (2026-12-27): no reason to move.** It matches Spectre's help more closely than DotMake
> did and it has the better validation story, but it is the only one of the three with **no extensible help**,
> and it has no model binding at all - so every option is written twice. The spikes under `spikes/` are the
> record of what it would involve.

Evaluated the same way DotMake was - by porting one app of each shape, in full, under `spikes\`, with the app
logic linked from the real app so that only the command line layer differs:

| Spike | Ports | Notes |
|---|---|---|
| `System.CommandLine.Spike.BannerText` | `apps\BannerText` - single command | [notes.md](spikes/System.CommandLine.Spike.BannerText/notes.md) |
| `System.CommandLine.Spike.BackgroundTimer` | `apps\BackgroundTimer` - eight commands | [notes.md](spikes/System.CommandLine.Spike.BackgroundTimer/notes.md) |
| `System.CommandLine.Spike.Common` | the header, copyright and `EXAMPLES` section the library has no equivalent of | shared by the two app ports |

Each spike's `help-output.txt` holds its help text, to read against `.docs\HelpText\<App>*.About.txt`.

### The headline finding: the help API is internal

`HelpBuilder`, `HelpBuilder.Default`, `HelpContext` and `TwoColumnHelpRow` are **internal in every released
System.CommandLine** - 2.0.0, every 2.0.x, and 3.0.x. Only the 2.0.0-rc.1 preview made them public, which is
where the "customize the help layout" samples still on the web come from. `HelpAction` is sealed, and its
`Builder` property is typed as the internal `HelpBuilder`, so it cannot be set either.

What is left is that `HelpAction.Invoke(ParseResult)` is public, so an action of our own can write something,
call it, and write something more. That buys sections **before and after** the built-in help and nothing at all
**inside** it: the headings, the indentation, the column layout, the `[default: x]` suffix and the value
placeholders are fixed. `Usage:` cannot be made `USAGE:`, there can be no `DEFAULT` column, and there is no
place to put a `VALUES:` section. Anything that has to change in there means writing the whole help by hand,
walking the command tree - which is most of what `CommonHelpProvider` already does.

For comparison: Spectre hands over a `HelpProvider` to subclass, and DotMake hands over a layout -
`CliHelpBuilder.GetLayout` is virtual - to append sections to.

### What it does for us that Spectre needed code for

- **Every alias of an option is listed** - but in case-insensitive alphabetical order, not declaration order,
  so the app's "short form first" convention cannot be kept and is not even consistent down a list
  (`--HeaderLineChar, --hlc` but `--flc, --FooterLineChar`, from identical code).
- **Default values are shown**, from a `DefaultValueFactory` lambda that is type checked, rather than a
  `[DefaultValue]` attribute that has to agree with the property initialiser.
- **The values of an enum option are shown**, and suggested back ("Did you mean one of the following?") on a bad
  value.
- **A command's required argument is shown next to it** in the command list - `start <name>`, which
  `CommonHelpProvider.GetCommands` has to add back for Spectre and DotMake could not do at all.
- **Command aliases are listed**, which Spectre drops silently.
- **An option declared once and applied to every subcommand** (`Option.Recursive`), which Spectre cannot do.
- **Response files** (`@file`), on by default.
- **A custom parser per option** (`Option<T>.CustomParser`) - a direct answer to
  `AlternateSpellingEnumConverter`, which nothing was found for in DotMake.
- **Help and error output go to plain `TextWriter`s** (`InvocationConfiguration.Output` / `Error`), instead of
  the `AnsiConsole` / `Console.SetOut` juggling in `BaseOutputTest`.
- **`Settings.Validate()` ports as it stands**, into `Command.Validators` - it runs as part of parsing, and
  `AddError` makes a parse error of it, so the action never runs. DotMake has no equivalent at all. It also
  collects every failure rather than stopping at the first, which is an improvement on Spectre.
- **Command names and listing order are just what is written** - no casing convention, no `Children` list.
- A command per class, and no registration code, so `ConfiguratorExtensions`, `ICustomCommand.GetCommandName()`
  and `CommonCommandApp.RegisterCommand` would all go.

### What it has no answer for

- **No model binding.** This is the big one. An option is an `Option<T>` *object*, and its value is read back
  out of the `ParseResult` by that same object - so every option is written twice, once as a field and once
  where it is read. BannerText's command file goes from 152 lines under Spectre to 215 doing identical work.
  There is no `[Description]`, no `[CommandOption]`, no settings class.
- **No header, copyright or description in the help**, and no `{Now:yyyy}` expansion - Spectre's help provider
  writes all of them, DotMake writes most. `AppInfo` + `AppHelpAction` do it here.
- **No examples**, and nowhere to declare them - there are no attributes, so they live on the command object.
- **No mutually exclusive required groups**, which DotMake has (`RequiredGroups`). `purge`'s "exactly one of
  `-d` / `-H`" stays hand-written, as it is under Spectre, and nothing in the help says the rule exists.
- **No `.options` file support.** `ArgumentsFileExpander` (300 lines) would carry over, and
  `ParserConfiguration.ResponseFileTokenReplacer` is a real seam to hang it on - but `CommandArgumentSchema`
  reads Spectre's attributes to learn which options take a value, and with no attributes to read it would have
  to walk the `Option` objects instead. The `OPTIONS FILES` footer, `-@` / `-$` and the `+`/`-` flag suffixes
  are all ours to keep either way.
- **No `NOTES:` section**, and no sensible place to put one.

### Writing the missing sections ourselves

`spikes\System.CommandLine.Spike.Common` is **417 lines** - against DotMake's 224, and nothing at all for
Spectre, where `config.AddExample` and `CommonHelpProvider` cover it between them. It holds `AppInfo` (the
assembly metadata and the `{Now:yyyy}` expansion), `AppHelpAction` (the header, the copyright and `EXAMPLES`,
wrapped around the built-in help), `AppVersionAction` (the version without its `+commit` metadata),
`AppCommand` (a command that carries its examples) and `AppRunner` (the start-up, the error format and the
`-!` alias).

The seam `AppHelpAction` uses - wrapping `HelpAction` rather than extending it - is the one the old
`feature/system-commandline-library` branch found, in a 21-line `CustomHelpWriterAction`. That is the only
thing on that branch worth keeping, and it is kept here.

### Help output: what changes

Headings become `Description:` / `Usage:` / `Arguments:` / `Options:` - title case with a colon, and
**unchangeable**, coming from internal localization resources. Defaults are inline rather than in a column,
enum values sit in the value placeholder and are sorted alphabetically rather than left in declaration order,
value placeholders repeat the option name (`--HeaderLineChar, --hlc <hlc>`), and wrapped lines keep their
trailing whitespace (which `TrimTrailingWhitespaceRenderable` strips for Spectre). The 2 space indentation no
longer differs: Spectre's has since been reduced to 2 as well (`CommonHelpProvider.IndentSize`).

A command's inherited options are listed before its own, and subcommands are listed in the order they were
added - both as Spectre does, and both the opposite of DotMake. Commands get a `Description:` section of their
own, as under Spectre, where DotMake wrote a one-line synopsis. `Options:` is listed before `Commands:`, where
Spectre writes `COMMANDS:` first.

`.scripts\PopulateHelpText.ps1` would need changing either way: it decides it has found help text by looking
for `USAGE:`. (It used to pick commands out of the `COMMANDS:` section by their 4-space indent too; it now
takes the indent from the first line of the section, so that part no longer cares.)

### Traps found

- **A typo'd option is silently swallowed into a multi-valued argument.** `BannerText "x" --nope` prints a
  two-line banner reading "x" and "--nope", and exits 0. `TreatUnmatchedTokensAsErrors` is already true and
  does not help, because `<text>` has arity `OneOrMore` and takes the token first. Spectre rejects it.
  **DotMake does the same thing**, being built on System.CommandLine - which the DotMake spike did not find.
- **Parse errors print every message and then the whole help.** `ParseResult.Action` has no setter and
  `ParseErrorAction` cannot be replaced through configuration, so the only way to get the apps' `ERROR:
  <message>` is to check `parseResult.Action is ParseErrorAction` before invoking and handle it yourself.
- **`InvocationConfiguration.EnableDefaultExceptionHandler` is on by default** and prints the whole stack
  trace; it has to be turned off for an exception to reach the app's own `try`/`catch`.
- **No arguments at all is a parse error, not help.** `BackgroundTimer` on its own says "Required command was
  not provided." where both Spectre and DotMake print the help and exit 0.
- **An unknown command reports two errors** - "Required command was not provided." *and* "Unrecognized command
  or argument 'wibble'." - where Spectre says one.
- **`Console.OutputEncoding` is not set**, so the `©` in the copyright comes out as `?` on a console still on
  the OEM code page. Spectre sets it.
- **`Name` is taken** on a command class - it is `Symbol.Name` - so an option or argument called "name" needs a
  different field name.

## Summary: Spectre.Console.Cli vs System.CommandLine

| | Spectre.Console.Cli 0.57.2 | System.CommandLine 3.0.1 |
|---|---|---|
| How a command is declared | `Command<Settings>` + nested `Settings`, attributes on properties | one `Command` subclass, `Option<T>` objects as fields |
| Binding | attributes to properties | none - read values back from the `ParseResult` |
| Options written | once | twice (declared, then read) |
| Validation hook | `Settings.Validate()`, first failure wins | `Command.Validators`, collects all failures |
| Declarative validation | none | files, directories, paths, `AcceptOnlyFromAmong` |
| Custom value parsing | `[TypeConverter]` | `Option<T>.CustomParser` |
| Help extensibility | subclass `HelpProvider` - fully open | **none** - the builder is internal; wrap the action to add sections around it |
| Help headings | `USAGE:` - ours, because the provider is ours | `Usage:` - fixed |
| App header / copyright in help | yes (`CommonHelpProvider`) | no - write it yourself |
| Examples in help | `config.AddExample`, root only | none - write it yourself; can be per command |
| All aliases listed | no (first of each) - hence `GetOptions` | yes, but alphabetically, not as declared |
| Defaults listed | yes, in a `DEFAULT` column | yes, inline as `[default: x]` |
| Enum values listed | yes, appended to the description | yes, in the value placeholder, sorted |
| Command's argument in the command list | no - hence `GetCommands` | yes |
| Command aliases listed | no | yes |
| Recursive option | no | yes (`Option.Recursive`) |
| Required option groups | no | no (DotMake does) |
| Response files | ours (`ArgumentsFileExpander`) | built in (`@file`), plus a seam for ours |
| Output | `IAnsiConsole` | plain `TextWriter`s |
| Colour in help | yes | no |
| Unknown option | error | error, unless a multi-valued argument eats it first |
| No arguments | help | parse error |
| Shared code this repo needs | `CommonCommandApp` + `CommonHelpProvider`, 791 lines | `Spike.Common`, 417 lines, and the gaps above stay gaps |

**Where System.CommandLine wins:** validation, custom parsing, response files, recursive options, and four
things in the help that `CommonHelpProvider` was written to fix (all aliases, command arguments, command
aliases, enum values). It is also in the BCL, so there is no third-party dependency and no colour machinery.

**Where Spectre wins:** the help is *ours*. Every heading, column and section in `.docs\HelpText` exists
because `CommonHelpProvider` could be written, and under System.CommandLine most of it could not be - not
without replacing the help wholesale, which is more code than `CommonHelpProvider` is now. Model binding is
the other: thirteen options bound by attribute, against thirteen declared and read by hand.

**Conclusion:** the help alone settles it. The repo pins its help text in `.docs\HelpText` and snapshot-tests
it, and System.CommandLine offers no way to produce it. Staying on Spectre.Console.Cli.

Against DotMake, which was evaluated first: System.CommandLine is the better *parser* (validation, custom
parsing, command listing, ordering) and the worse *library to build an app with* (no binding, no extensible
help, no required groups). DotMake is System.CommandLine with the binding and the help put back - which is
exactly what the comparison shows.
