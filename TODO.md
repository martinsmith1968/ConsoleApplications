# To Do

## General

### Library Evaluation and Selection

- [x] Argument parsing library selected: **Spectre.Console.Cli**
  - All apps are now on it (see [CommandLineLibraries.md](CommandLineLibraries.md))
  - Shared setup lives in `ConsoleApplications.Common` (`CommonCommandApp`, `CommonCommandSettings`, `CommonHelpProvider`)
  - Ookii.CommandLine is now only referenced by its spike
  - Remaining gaps against the original requirements are tracked under Fixes below
    (repeated array options in arguments files)

#### Evaluation (historical)

##### Ookii.Commandline

- Rating: **40%**
- [Notes](spikes/Ookii.CommandLine.Spike.SingleCommand/notes.md)

##### CommandlineParser

- Rating: **10%**
- [Notes](spikes/CommandLineParser.Spike.SingleCommand/notes.md)

Not evaluated (superseded by the Spectre.Console.Cli decision): CommandLineUtils, CliFx, CommandDotNet,
System.CommandLine.

### Fixes

- [x] Spectre Console option ordering (`CommonHelpProvider.GetOptionRows`)
  - Command's own options first, then `--ignore-default / local-arguments-file`, then `-h|--help` / `--version` last
  - `-?` is shown as a help alias (Spectre already accepted it); `-@` / `-$` are the ignore-file aliases
- [x] Help grid is padded to full width (`TrimTrailingWhitespaceRenderable` strips trailing padding)
- [x] Arguments files implemented (`ArgumentsFileExpander`): `<app>[.<command>].options` from exe folder, home folder, current folder, then the command line (`@file` supported); `-@` / `--ignore-default-arguments-file` skips exe+home, `-$` / `--ignore-local-arguments-file` skips current folder
  - `@@value` escapes a literal `@value` argument
  - Nested `@file` includes (a line starting with `@` inside any arguments file) are an error; use `@@` for a literal `@`
  - Known limits: repeated array options append rather than override; `-@`/`-$` are translated by the expander because Spectre only allows letter short names
- [x] `-!` for version output (common to every app using `CommonCommandApp.Configure`; mapped to `--version` by `ArgumentsFileExpander`)
- [x] Negatable booleans: a `+` / `-` suffix switches a flag on / off (`-u-`, `--show-header+`), on the command line or in an arguments file
  - Translated to an explicit value (`-u=false`) by `ArgumentsFileExpander`, so a command line can switch off a flag an arguments file switched on
  - Help shows `+/-` after every flag

### Help text and docs

- [x] Enum options list their valid values in help (`Values: ...`, added centrally in `CommonHelpProvider`)
- [x] Help header no longer prints "Copyright © Copyright ©" (and omits the line if an app has no copyright text)
- [x] Help wraps at `CommonCommandApp.RedirectedOutputWidth` (200) when output is redirected, not 80
- [x] `.scripts\PopulateHelpText` builds each app, captures `-!` / `-?` / `<command> -?` and binds them into `.docs\<App>.md`
- [ ] Positional enum arguments don't list their values in help
  - IniFileHandler `<command>` (Read, Write) - easy win
  - SpecialFolders `[name]` has ~50 values, so needs a different approach (e.g. a hint to list them)
- [ ] Alternate spellings accepted by enum converters (e.g. `Center` for `Centre`) aren't shown in the `Values:` list
- [ ] Invalid enum values give "Failed to convert 'x' to ..." - Spectre drops the converter's own valid-values message, so show the valid values
- [ ] `.docs\<App>.md` files only have a one line overview - add examples and option notes
- [ ] `CommonHelpProvider.GetParameterType` reads Spectre's internal option type by reflection - revisit on Spectre upgrades

### Versioning

- [x] Common version for all projects in `Directory.Build.props` (`4.0.0.0-dev`); CI overrides it with `-p:Version=...`
  - Help header and `-!` show the full version (e.g. `4.0.0.0-dev`)
- [x] `Directory.Build.props` (`VersionMajor` / `VersionMinor`) is the single source of truth for the major/minor; `ci-build.yml` reads them from it in its setup job
- [ ] Confirm the first CI run passes (the setup job now checks out and reads `Directory.Build.props`)

### Tests

- [ ] Snapshooter snapshot of the help output (`-?`) for each app, so changes to the shared help provider show up everywhere
  - No test project yet: BackgroundTimer, Calendar, FigLetText, IniFileHandler, PauseN, SpecialFolders, VarList

### CI

- [X] `ci-build.yml` still has the "Copied from WinFormsApplications - needs adjusting" note - review it
- [ ] CI publishes every project under `apps\`, including the BackgroundTimer stub

### BackgroundTimer

- [ ] Only a stub (prints "Hello, World!"): implement or remove
- [ ] Doesn't use `CommonCommandApp.Configure`, so has no `-?` / `-!` and no `.docs` entry

### GUIDGenerator

- [ ] `--ShowHeader` is accepted but does nothing (marked "not yet implemented" in the help)
- [ ] `--CopyToClipboard` is accepted but nothing is copied (the text is built, then discarded)

### DiskSummary

- [x] `space` command: Table (top 3 largest highlighted red), Breakdown and Barchart styles; order by Name / TotalSize, descending, optional totals row
- [ ] Size on disk (cluster-rounded) as well as file length
- [ ] Make the number of highlighted folders an option (currently fixed at 3)

### TomlFileHandler

- [ ] Implement `delete` and `export` (currently `NotImplementedException` stubs)
- [ ] Add tests for the Spectre command layer (existing 85 tests cover the services only)
- [ ] Tidy `ValueIndex` validation beyond rejecting negatives
- [x] `CommonHelpProvider` header printed "Copyright © Copyright © ..." (fixed)

### Toaster (see `apps/Toaster/Todo-Toaster.md` for detail)

- [ ] Verify by eye: animations, text contrast, alignment, mixed-DPI monitors
- [ ] Stress-test the host start-up / shutdown race
- [ ] Cap stack height and toast height
- [ ] `-s 0` toasts never expire and have no "dismiss all"
- [ ] Help / error output from a `WinExe` console

### Enhancements

- [ ] Add legacy apps
  - [ ] TaskbarAlert
  - [ ] PEInfo
