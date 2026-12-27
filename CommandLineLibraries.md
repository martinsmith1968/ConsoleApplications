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
runs the heading through the symbol name casing convention, which drops punctuation). Indentation is 2 spaces
not 4, defaults are inline rather than in a column, enum values sit in the value placeholder and are sorted
alphabetically rather than left in declaration order, and nothing is wrapped when output is redirected.

A command's own options are listed before the ones it inherits (Spectre does the reverse), and subcommands are
listed alphabetically unless the root command names them in order via `Children`.

The enum values going in the placeholder also means there is no equivalent of the `VALUES:` section, which
exists because SpecialFolders' `[name]` runs to 47 values and 657 characters - as a
`<AdminTools|ApplicationData|...>` placeholder that would be unreadable, so that section would have to be
written ourselves too (the same way as `EXAMPLES`), or those options given a `HelpName`.

`.scripts\PopulateHelpText.ps1` would need changing either way: it decides it has found help text by looking
for `USAGE:`, and picks commands out of the `COMMANDS:` section by their 4-space indent.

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
