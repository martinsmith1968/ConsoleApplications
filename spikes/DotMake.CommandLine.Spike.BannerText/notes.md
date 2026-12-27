# BannerText on DotMake.CommandLine

A port of `apps/BannerText` - a **single command** app - from Spectre.Console.Cli to DotMake.CommandLine 3.8.0.

The app's own logic (`Configuration`, `Services`) is linked from the real app rather than copied, so the only
thing that differs is the command line layer. `AssemblyName` is `BannerText`, so the help output below can be
read against `.docs/HelpText/BannerText.About.txt` line for line.

See `../DotMake.CommandLine.Spike.BackgroundTimer/notes.md` for the multi-command findings, and
`../../CommandLineLibraries.md` for the overall verdict.

## What the migration looked like

| | Spectre | DotMake |
|---|---|---|
| `Program.cs` | 35 lines | 38 lines (**9** without the two house-style tweaks below) |
| the command | 152 lines | 131 lines |
| classes | `Command<Settings>` + nested `Settings` | one class |

- The `Command` / `Settings` split goes away: the options, their defaults and `Run()` live on one class.
- `[Description]` + `[CommandOption("--hlc|--HeaderLineChar")]` + `[DefaultValue('*')]` becomes
  `[CliOption(Aliases = ["--hlc"], Description = "...")]` and a property initialiser - the default value is
  the C# default, not an attribute argument, so it is type checked.
- The long names are generated from the property names. `NameCasingConvention = PascalCase` keeps the app's
  existing `--HeaderLineChar`; the DotMake default would have produced `--header-line-char`.
- `ShortFormAutoGenerate = CliNameAutoGenerate.None` is needed because this app's short forms (`--hlc`,
  `--tpgs`) are hand-picked, not initials. Leaving it on would add `-h`-style forms of its own.
- `CommonCommandApp.Configure` has no counterpart and is not needed: the application name, version,
  description and copyright all come off the assembly already, unmatched tokens are already errors, and
  option names are already case sensitive.
- `Settings.Validate()` has no counterpart (see below), so it is called by hand from `Run()`.

## Help output

Out of the box, `Program.cs` is one line - `Cli.RunAsync<BannerTextCommand>(args)` - and the help looks like
this (headings in title case, no `-!`):

```text
BannerText v4.0.0.0-dev
Copyright © 2004-{Now:yyyy} Martin Smith

Prints text banners, with alignment and header/footer/affix options

Usage:
  BannerText <text>... [options]

Arguments:
  <text>  The text line(s) to display [required]

Options:
  --hlc, --HeaderLineChar <HeaderLineChar>    The character to use for header lines [default: *]
  ...
  -?, -h, --help                              Show help and usage information
  --version                                   Show version information
```

`help-output.txt` holds the current output, with two tweaks applied in `Program.cs` to get closer to the house
style: `CliTheme.HeadingCasing` for `USAGE` / `OPTIONS`, and `-!` added to the built-in version option through
the `System.CommandLine` parser that `Cli.GetParser` hands back.

### Against the Spectre output

Same: the header line (`BannerText v4.0.0.0-dev`), the copyright line, the description, every option with
every one of its aliases, the enum values for `--ta`, and every default value.

Different:

- **Headings** - `USAGE` / `ARGUMENTS` / `OPTIONS`, with no trailing colon. `HeadingCasing` runs the heading
  through the same casing convention used for symbol names, which drops the punctuation; `HeadingNoColon =
  false` does not bring it back. Only `CliHelpBuilder` could, and `.scripts/PopulateHelpText.ps1` keys off
  `USAGE:` to decide it has found help text.
- **Defaults** are inline (`[default: *]`) rather than in a `DEFAULT` column of their own.
- **Value placeholders** are repeated per option (`--hlc, --HeaderLineChar <HeaderLineChar>`), which is noisy
  with long PascalCase names. `HelpName` can shorten them one option at a time.
- **Enum values** are in the placeholder (`<Center|Left|Right>`) rather than appended to the description
  (`Values: Left, Right, Center`), and are **sorted alphabetically** rather than left in declaration order -
  so `Left` no longer reads first.
- **`EXAMPLES` is ours now.** DotMake has nothing like `config.AddExample`, but its help layout is
  extensible, so the section is written by `DotMake.CommandLine.Spike.Common` (see below) - the four examples
  come out the same as Spectre's.
- **No `OPTIONS FILES` footer**, because there are no `.options` files (see below).
- **`{Now:yyyy}` in the copyright is not expanded** - the Spectre help provider does that, DotMake prints the
  assembly attribute as it stands.
- **Indentation** is 2 spaces, which Spectre's was later reduced to as well
  (`CommonHelpProvider.IndentSize`), so this is no longer a difference. Nothing is wrapped when the output is
  redirected, though (Spectre wraps at
  80 unless told otherwise, which is why `CommonCommandApp.RedirectedOutputWidth` exists). A help line here
  reached 304 characters. `CliHelpBuilder` takes a max width, so this is settable.
- **`-!`/`--version` prints `4.0.0.0-dev+d0b27cd7...`** - the full informational version. The Spectre apps
  strip the `+commit` metadata in `CommonCommandApp.GetApplicationVersion`.

## Features

Built in, where Spectre needed work:

- **Every alias of an option is listed.** `CommonHelpProvider.GetOptions` exists largely because Spectre shows
  only the first short and first long name.
- **Default values are shown** without being restated in an attribute.
- **Enum values are offered** on a bad value, with "Did you mean one of the following?" and the list.
- **Response files** (`@file`) are built in and on by default - verified.
- **The help layout is extensible**, which is what made the `EXAMPLES` section possible - see
  `../DotMake.CommandLine.Spike.Common`.
- **Help and error output go to `CliSettings.Output` / `Error`** (plain `TextWriter`s), so snapshot tests
  need none of the `AnsiConsole` / `Console.SetOut` juggling in `BaseOutputTest` - verified separately.

Missing, against what this app uses today:

- **No validation hook.** There is no `Settings.Validate()`. `[CliOption(ValidationRules = ...)]` covers
  existing/non-existing files, directories, paths and URIs, plus `ValidationPattern` (a regex) - but nothing
  numeric, and nothing that compares two options, which is all this app's validation does. It stays
  hand-written in `Run()`, and runs *after* parsing rather than as part of it.
- **No examples** - though the help layout can be extended to add them, which is what
  `DotMake.CommandLine.Spike.Common` (224 lines) does: a `[CliExamples]` attribute on the command, and an
  `ExamplesHelpBuilder : CliHelpBuilder` that overrides the virtual `GetLayout` to append the section.
  `parser.WithExamples(theme)` installs it by setting `CustomHelpAction.Builder`, which is public.
- **No `.options` file support.** `ArgumentsFileExpander` reads `BannerText.options` from the application
  folder, the home folder and the current folder, and handles `-@` / `-$` and `+`/`-` flag suffixes. DotMake's
  response files cover `@filename` only; the rest would carry over unchanged, except that
  `CommandArgumentSchema` reads Spectre's attributes to learn which options take values, so it would need
  reworking for `[CliOption]`.

Not used by this app, but worth knowing before any wider move: nothing was found for `[TypeConverter]` /
`AlternateSpellingEnumConverter`, which FigLetText, SpecialFolders and Toaster rely on to accept "Centre" for
`Center` (and which `CommonHelpProvider` renders as "Centre (or Center)"). `AllowedValues` lists extra values
for completion, but the binding would still have to accept them. Untested here.
