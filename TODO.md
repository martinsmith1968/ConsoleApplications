# To Do

## General

### Library Evaluation and Selection

- [x] Argument parsing library selected: **Spectre.Console.Cli**
  - All apps are now on it (see [CommandLineLibraries.md](CommandLineLibraries.md))
  - Shared setup lives in `ConsoleApplications.Common` (`CommonCommandApp`, `CommonCommandSettings`, `CommonHelpProvider`)
  - Ookii.CommandLine is now only referenced by its spike
  - Remaining gaps against the original requirements are tracked under Fixes below
    (options-file overriding, help option ordering, negatable booleans, `-!` version output)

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
- [ ] Remaining gaps against original parser requirements
  - Negatable booleans (e.g. `-u-`)
  - `-!` for version output
- [ ] Push `task/app-alignment` / raise a PR (3 local commits, no upstream) and confirm `ci-build.yml` passes after the Ookii removal

### TomlFileHandler

- [ ] Implement `delete` and `export` (currently `NotImplementedException` stubs)
- [ ] Add tests for the Spectre command layer (existing 85 tests cover the services only)
- [ ] Tidy `ValueIndex` validation beyond rejecting negatives
- [ ] `CommonHelpProvider` header prints "Copyright © Copyright © ..." (assembly copyright already contains the prefix)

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
