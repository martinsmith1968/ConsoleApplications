# BannerText on System.CommandLine

A port of `apps/BannerText` - a **single command** app - from Spectre.Console.Cli to System.CommandLine 3.0.1.

The app's own logic (`Configuration`, `Services`) is linked from the real app rather than copied, so the only
thing that differs is the command line layer. `AssemblyName` is `BannerText`, so the help output below can be
read against `.docs/HelpText/BannerText.About.txt` line for line.

See `../System.CommandLine.Spike.BackgroundTimer/notes.md` for the multi-command findings, and
`../../CommandLineLibraries.md` for the overall verdict.

## The one thing to know first

**The help API is internal.** `HelpBuilder`, `HelpBuilder.Default`, `HelpContext` and `TwoColumnHelpRow` are
all internal in every released System.CommandLine - 2.0.0, every 2.0.x, and 3.0.x. Only the 2.0.0-rc.1
preview made them public, and that is where the "customize the help layout" samples still on the web come
from. `HelpAction` is sealed, and its `Builder` property is typed as the internal `HelpBuilder`, so it cannot
be set either.

What is left is that `HelpAction.Invoke(ParseResult)` is public, so an action of our own can write something,
call it, and write something more. `AppHelpAction` in `../System.CommandLine.Spike.Common` does exactly that.
That buys sections **before and after** the built-in help and nothing at all **inside** it - the headings, the
indentation, the column layout, the `[default: x]` suffix and the value placeholders are fixed. Anything that
has to change in there means writing the whole help by hand, walking the command tree, which is most of what
`CommonHelpProvider` (625 lines) already does for Spectre.

Spectre hands over a help provider to subclass; DotMake hands over a layout to append to. System.CommandLine
hands over neither.

## What the migration looked like

| | Spectre | System.CommandLine |
|---|---|---|
| `Program.cs` | 35 lines | 32 lines (**1** without the house-style pieces in `Spike.Common`) |
| the command | 152 lines | 215 lines |
| classes | `Command<Settings>` + nested `Settings` | one class |
| shared code it needs | `CommonCommandApp` + `CommonHelpProvider` (791 lines) | `Spike.Common` (417 lines) |

- **There are no attributes and no model binding.** An option is an `Option<T>` *object*, and its value is read
  back out of the `ParseResult` by that same object. So every option is written twice - once as a field, once
  in `ToBannerOptions` - where Spectre and DotMake both bind straight onto properties. That is the whole of why
  this command file is 63 lines longer than Spectre's doing identical work.
- The upside of the same thing: the default value is a `DefaultValueFactory` lambda, so it is type checked and
  cannot drift from the property as Spectre's `[DefaultValue('*')]` can.
- **The names are only ever what is written here.** Nothing is generated from a property name, so there is no
  casing convention to set (DotMake needed `NameCasingConvention = PascalCase` to keep `--HeaderLineChar`) and
  no automatic short form to turn off (DotMake needed `ShortFormAutoGenerate = None`).
- **`Settings.Validate()` ports as it stands**, into `Command.Validators`. It runs as part of parsing and
  `AddError` makes a parse error of it, so the action never runs - the same contract Spectre has, and the thing
  DotMake has no answer for at all (the DotMake spike had to call its validation by hand from `Run()`).
  Spectre stops at the first failure; `Validators` collects them all, which is why `AppRunner` prints every
  error rather than just the first.
- **`CommonCommandApp.Configure` mostly has nothing to answer to**: unmatched tokens are already errors
  (`TreatUnmatchedTokensAsErrors`), and names are already case sensitive. The application name and version are
  not settings at all - nothing reads the assembly, so `AppInfo` does it.

## Help output

Out of the box, `Program.cs` is one line - `new BannerTextCommand().Parse(args).Invoke()` - and the help has no
header, no copyright and no examples at all. `help-output.txt` holds what it looks like with
`System.CommandLine.Spike.Common` installed.

### Against the Spectre output

Same, and closer than DotMake managed:

- The header line (`BannerText v4.1.0.0-dev - Print text banners in the console`) - written by `AppHelpAction`,
  and including the description, which Spectre puts there and DotMake does not.
- The copyright line, **with `{Now:yyyy}` expanded** - `AppInfo` does that, as `CommonHelpProvider` does for
  Spectre. DotMake printed the token as it stands.
- A `Description:` section, where DotMake wrote a one-line synopsis.
- Every option with every one of its aliases, every default value, and the enum values for `--ta`.
- `-!`/`--version` printing `4.1.0.0-dev` with no `+commit` metadata - `VersionOption.Action` is settable, so
  only what it prints had to be replaced. DotMake had no such seam.
- `-?`, `-h` and `--help` all work, as they do under Spectre.
- Four `EXAMPLES` lines, the same four in the same order.

Different:

- **Headings** are `Description:` / `Usage:` / `Arguments:` / `Options:` - title case with a colon, where
  Spectre writes `DESCRIPTION:` / `USAGE:`. They come from internal localization resources and **cannot be
  changed at all** - not even the casing, which DotMake at least exposed through `CliTheme.HeadingCasing`.
  `.scripts/PopulateHelpText.ps1` decides it has found help text by looking for `USAGE:`, so it would need
  changing.
- **Aliases are listed in case-insensitive alphabetical order, not declaration order.** The help shows
  `--HeaderLineChar, --hlc` but `--flc, --FooterLineChar`, from the same code, because "he" sorts before "hl"
  and "fl" before "fo". The app's convention of the short form first cannot be kept, and the order is not even
  consistent down the list. Spectre shows only the first of each (which is why `CommonHelpProvider.GetOptions`
  was cloned); DotMake shows them in declaration order.
- **Defaults are inline** (`[default: *]`) rather than in a `DEFAULT` column of their own, and `[default: 0]`
  is shown for the two options the Spectre help shows a bare `0` for.
- **Value placeholders repeat the option name** - `--HeaderLineChar, --hlc <hlc>`. `Option.HelpName` shortens
  them one at a time, but setting it on an enum option *replaces* the `<Center|Left|Right>` list, so there is
  no way to have both a short placeholder and the values.
- **Enum values are in the placeholder** rather than appended to the description (`Values: Left, Right,
  Center`), and are **sorted alphabetically** rather than left in declaration order - the same as DotMake.
- **Wrapped lines keep their trailing whitespace** (Spectre has `TrimTrailingWhitespaceRenderable` for
  exactly that). The 2 space indentation was a difference when this was written; Spectre's has since been
  reduced to 2 as well (`CommonHelpProvider.IndentSize`), so it no longer is.
- **No `OPTIONS FILES` footer**, because there are no `.options` files - see below.
- **The EXAMPLES section has to come last**, after the built-in help, because there is nowhere else to put it.
  Spectre's is also last, so this happens to match; it is luck rather than a choice.

### What the house style cost

`System.CommandLine.Spike.Common` is 417 lines, against DotMake's 224 and nothing at all for Spectre
(`config.AddExample` and `CommonHelpProvider` cover it between them). The extra over DotMake is the header,
the copyright line, the `{Now:yyyy}` expansion, the version format and the error format - all of which DotMake
gave for free or nearly so, and none of which System.CommandLine does.

## Features

Built in, where Spectre needed work:

- **Every alias of an option is listed** (order notwithstanding).
- **Default values are shown**, from the `DefaultValueFactory` rather than a restated attribute.
- **Enum values are offered on a bad value**: "Did you mean one of the following?" and the list.
- **Response files** (`@file`) are on by default - verified against the real app's behaviour.
- **A custom parser per option** (`Option<T>.CustomParser`), which is the answer to
  `AlternateSpellingEnumConverter` that nothing was found for in DotMake. Verified separately: a parser that
  accepts "Centre" for `Center` and adds its own error message for anything else works, and the message
  survives to the output intact.
- **Help and error output go to `InvocationConfiguration.Output` / `Error`** (plain `TextWriter`s), so snapshot
  tests need none of the `AnsiConsole` / `Console.SetOut` juggling in `BaseOutputTest`.

Missing, against what this app uses today:

- **No examples.** `AppHelpAction` writes the section; the examples live on the command object, because there
  are no attributes to put them in.
- **No header, copyright or description in the help.** `AppInfo` + `AppHelpAction`.
- **No `.options` file support.** `ArgumentsFileExpander` (300 lines) would carry over, and
  `ParserConfiguration.ResponseFileTokenReplacer` is a real seam to hang it on - but
  `CommandArgumentSchema` reads Spectre's attributes to learn which options take a value, and with no
  attributes to read it would have to walk the `Option` objects instead. The `OPTIONS FILES` footer, `-@` /
  `-$` and the `+`/`-` flag suffixes are all ours to keep either way.
- **`Console.OutputEncoding` is not set**, so the `©` in the copyright comes out as `?` on a console still on
  the OEM code page. Spectre sets it; `AppRunner.TryUseUtf8Output` does it here.

## Traps

- **A typo'd option is silently swallowed into a multi-valued argument.** `BannerText "x" --nope` prints a
  two-line banner reading "x" and "--nope", and exits 0. `TreatUnmatchedTokensAsErrors` is already true; it
  does not help, because `<text>` has arity `OneOrMore` and takes the token first. Spectre rejects it -
  `ERROR: Unknown option 'nope'.` **DotMake does the same thing as this**, being built on System.CommandLine,
  which the DotMake spike did not find.
- **Parse errors print every message and then the whole help**, where the apps print `ERROR: <message>` and
  stop. `ParseResult.Action` has no setter and `ParseErrorAction` cannot be replaced through configuration, so
  the only way to change it is to check `parseResult.Action is ParseErrorAction` before invoking and handle it
  yourself - which is what `AppRunner` does.
- **`InvocationConfiguration.EnableDefaultExceptionHandler` is on by default**, and it prints the whole stack
  trace. It has to be turned off for an exception to reach the app's own `try`/`catch`, which is what Spectre's
  `PropagateExceptions()` does.
