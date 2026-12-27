# To Do

## General

### Library Evaluation and Selection

- [x] Argument parsing library selected: **Spectre.Console.Cli**
  - All apps are now on it (see [CommandLineLibraries.md](CommandLineLibraries.md))
  - Shared setup lives in `ConsoleApplications.Common` (`CommonCommandApp`, `CommonCommandSettings`, `CommonHelpProvider`)
  - Ookii.CommandLine is now only referenced by its spike
  - Remaining gaps against the original requirements are tracked under Fixes below
    (repeated array options in arguments files)

- [x] DotMake.CommandLine re-evaluated by migrating a whole app of each shape (see
  [CommandLineLibraries.md](CommandLineLibraries.md) for the verdict, and each spike's `notes.md` / `help-output.txt`)
  - `spikes/DotMake.CommandLine.Spike.BannerText` - single command; `spikes/DotMake.CommandLine.Spike.BackgroundTimer` - eight commands
  - Both link the real app's logic, so only the command line layer differs; both build clean and behave the same as the app
  - It gives us most of what `CommonHelpProvider` was written for (all aliases, defaults, enum values), plus
    required option groups and recursive options; it has no answer for a validation hook, the `.options`
    files, `NOTES:`, or `{Now:yyyy}` in the copyright line
  - `EXAMPLES` is no longer a gap: `spikes/DotMake.CommandLine.Spike.Common` (224 lines) adds the section by
    overriding the virtual `CliHelpBuilder.GetLayout` and installing the builder through the help option's
    public `CustomHelpAction.Builder`. Both spikes use it, and the output matches Spectre's example lines
    exactly - `NOTES:` and the copyright line are reachable the same way
- [x] Decided (2026-12-27): **staying with Spectre.Console.Cli for now.** The spikes stay in `spikes/` as the
  record of what a move would involve, rather than being acted on
  - What a move would cost, if it is ever revisited: the help output changes shape (headings, defaults column,
    enum value order), so every help snapshot and `.docs/HelpText/*` is regenerated, and
    `.scripts/PopulateHelpText.ps1` needs changing (it looks for `USAGE:`)
  - And: `ArgumentsFileExpander` carries over but `CommandArgumentSchema` must read `[CliOption]` instead
    of Spectre's attributes, and `NOTES:` / the copyright line need the same treatment as `EXAMPLES` already
    has in `spikes/DotMake.CommandLine.Spike.Common`

- [x] System.CommandLine evaluated the same way, by migrating a whole app of each shape (see
  [CommandLineLibraries.md](CommandLineLibraries.md) for the comparison against Spectre, and each spike's
  `notes.md` / `help-output.txt`)
  - `spikes/System.CommandLine.Spike.BannerText` - single command; `spikes/System.CommandLine.Spike.BackgroundTimer` - eight commands
  - Both link the real app's logic, so only the command line layer differs; both build clean and behave the same as the app
  - It is the better **parser**: `Settings.Validate()` ports straight into `Command.Validators` (and collects
    every failure, not just the first), `Option<T>.CustomParser` answers `AlternateSpellingEnumConverter`,
    `@file` is built in, options can be recursive, and the command list shows each command's argument and
    aliases - four of the things `CommonHelpProvider` was written to add back
  - It is the worse **library to build an app with**: no model binding at all (every option is declared as an
    `Option<T>` field and read back from the `ParseResult`, so BannerText's command goes 152 -> 215 lines), no
    required option groups, and no header, copyright or examples in the help
  - **The help API is internal** in every released version (2.0.0 onwards - only the 2.0.0-rc.1 preview made it
    public). `HelpAction` is sealed and its `Builder` is an internal type, so the only seam is to wrap
    `HelpAction.Invoke` and write sections around it. `USAGE:`, the `DEFAULT` column and a `VALUES:` section
    are all unreachable without replacing the help wholesale
  - `spikes/System.CommandLine.Spike.Common` is 417 lines (DotMake's equivalent is 224) and still does not
    close those gaps
- [x] `feature/system-commandline-library` is superseded and can be deleted
  - It was an attempt to move `apps/PauseN` to DotMake.CommandLine 2.8.0 in place, not to System.CommandLine,
    and that ground is covered by the DotMake spikes
  - The one thing on it worth keeping was `CustomHelpWriterAction` (21 lines) - wrapping the built-in
    `HelpAction` to write a header before delegating to it. That is the seam, and it now lives in
    `spikes/System.CommandLine.Spike.Common/AppHelpAction.cs`, credited there and in
    [CommandLineLibraries.md](CommandLineLibraries.md)

#### Evaluation (historical)

##### Ookii.Commandline

- Rating: **40%**
- [Notes](spikes/Ookii.CommandLine.Spike.SingleCommand/notes.md)

##### CommandlineParser

- Rating: **10%**
- [Notes](spikes/CommandLineParser.Spike.SingleCommand/notes.md)

Not evaluated (superseded by the Spectre.Console.Cli decision): CommandLineUtils, CliFx, CommandDotNet.

### Fixes

- [x] Spectre Console option ordering (`CommonHelpProvider.GetOptionRows`)
  - Command's own options first, then `--ignore-default / local-arguments-file`, then `-h|--help` / `--version` last
  - `-?` is shown as a help alias (Spectre already accepted it); `-@` / `-$` are the ignore-file aliases
- [x] Help grid is padded to full width (`TrimTrailingWhitespaceRenderable` strips trailing padding)
- [x] Help sections are indented by 2 spaces, not 4 (`CommonHelpProvider.IndentSize`)
  - The four grids `CommonHelpProvider` builds (`COMMANDS:`, `ARGUMENTS:`, `OPTIONS:`, `VALUES:`) take it from
    `IndentedColumn()`; the `NOTES:` / `OPTIONS FILES:` footer lines take it from `Indent`
  - `USAGE:` and `EXAMPLES:` come from Spectre's own help provider, which hard codes 4 through its internal
    `Composer.Tab()` and exposes no setting - so `GetUsage` / `GetExamples` now wrap what it writes in
    `ReindentRenderable`, which rewrites the leading whitespace of each rendered line. Cloning both methods was
    the alternative, and would have meant reproducing how a usage line is assembled
  - `.scripts/PopulateHelpText.ps1` found each command under `COMMANDS:` by a hard-coded 4-space indent, so it
    silently found no commands and deleted every `<App>-<command>.About.txt`; it now takes the indent from the
    first line of the section, so it no longer cares what the indent is
  - Every help snapshot and `.docs/HelpText/*` regenerated. Three descriptions that used to wrap
    (ExeInfo `<files>`, Toaster, DiskSummary `space`) now fit on one line, the indent having freed 2 columns
  - `DESCRIPTION:` is still written flush left by Spectre's `GetDescription`, as it always was - the only
    section not indented. Worth settling one way or the other
- [x] `apps/BackgroundTimer/BackgroundTimer.csproj` was saved as ISO-8859-1, not UTF-8
  - Its `©` was a lone `0xA9` byte, which MSBuild (reading the file as UTF-8) could not decode, so
    `AssemblyCopyright` held a replacement character and all nine `BackgroundTimer*.About.txt` files read
    `Copyright ? 2018-2026` instead of `Copyright ©`
  - `.editorconfig` already says `charset = utf-8` under `[*]`, so the file was simply in violation; it was the
    only csproj in the repo that was
- [x] Arguments files implemented (`ArgumentsFileExpander`): `<app>[.<command>].options` from exe folder, home folder, current folder, then the command line (`@file` supported); `-@` / `--ignore-default-arguments-file` skips exe+home, `-$` / `--ignore-local-arguments-file` skips current folder
  - `@@value` escapes a literal `@value` argument
  - Nested `@file` includes (a line starting with `@` inside any arguments file) are an error; use `@@` for a literal `@`
  - Known limits: repeated array options append rather than override; `-@`/`-$` are translated by the expander because Spectre only allows letter short names
- [x] `-!` for version output (common to every app using `CommonCommandApp.Configure`; mapped to `--version` by `ArgumentsFileExpander`)
  - Works anywhere on the command line: Spectre only honours `--version` as the first argument, so if it's asked for anywhere the rest of the command line is dropped
  - Covered end to end by `VersionOptionTests` (runs real command lines through Spectre), not just the argument translation
- [x] Negatable booleans: a `+` / `-` suffix switches a flag on / off (`-u-`, `--show-header+`), on the command line or in an arguments file
  - Translated to an explicit value (`-u=false`) by `ArgumentsFileExpander`, so a command line can switch off a flag an arguments file switched on
  - Help shows `+/-` after every flag
- [x] Command aliases: a command can declare alternative names (`ICustomCommand.GetAliases`) - Calendar's `month` / `year` also answer to `mon` / `yr`
  - An alias works anywhere the command name does, including finding the command's `.options` file - which stays named after the real name, whichever alias was typed (`CommandArgumentSchema.Matches`)
  - Help lists every name a command answers to (`month, mon`); Spectre's `ICommandInfo` doesn't expose the aliases a command was configured with, so `CommonHelpProvider.GetCommands` reads them back off the command type

### Help text and docs

- [x] Enum options list their valid values in help (`Values: ...`, added centrally in `CommonHelpProvider`)
- [x] Help header no longer prints "Copyright © Copyright ©" (and omits the line if an app has no copyright text)
- [x] Help wraps at `CommonCommandApp.RedirectedOutputWidth` (200) when output is redirected, not 80
- [x] `.scripts\PopulateHelpText` builds each app, captures `-!` / `-?` / `<command> -?` and binds them into `.docs\<App>.md`
- [x] Positional enum arguments list their valid values in help, as enum options already did (`CommonHelpProvider.GetArguments`)
  - Inline (`Values: ...`) while the list is under 120 characters, so a short enum reads exactly as an option's does
  - Longer lists go to a `VALUES:` section of their own: SpecialFolders `[name]` is 47 values and 657 characters, which inline would wrap to ten lines and bury the argument's own description
  - The threshold is on the length of the list, not on the kind of parameter, so an enum option that big would move there too (none is today - the longest shown inline is 70 characters)
  - (IniFileHandler's was the other one - now split into `read` / `write` commands, so no longer applies)
- [x] Alternate spellings (e.g. `Center` for `Centre`) are shown in the `Values:` list: `[AlternateSpelling("Center")]` on the enum member, read by the shared `AlternateSpellingEnumConverter<T>` (Toaster and FigLetText) and `CommonHelpProvider`
- [x] Invalid enum values show the valid values: `CommonCommandApp.GetErrorMessage` adds back the converter's message Spectre drops
- [x] Every `.docs\<App>.md` now has Examples (real output where it is the same on every machine, the command alone where it varies or is interactive) and Notes sections, after the generated Usage; `PopulateHelpText` leaves them alone
  - The example output was captured by running the built apps against scratch files, so re-check it if an app's output changes
- [x] `CommonHelpProvider.GetParameterType` no longer uses reflection: Spectre 0.57 exposes `ICommandParameterInfo.ParameterType`, which the help model's parameters also implement (the enum `Values:` in every help snapshot would change if that stopped being so)
- [x] Every app shows `EXAMPLES:` in its help, declared the same way: `ICustomCommand.GetExamples()` on the command, registered by `AddCustomCommandWithExtensions` (multi-command apps) or one `GetExamples().ToList().ForEach(e => config.AddExample(e))` line in `Program.cs` (single-command apps)
  - VarList declared examples that `Program.cs` never registered, so its help showed none at all
  - PauseN and TextViewer had theirs written inline in `Program.cs`; moved onto the command, leaving the output identical (their help snapshots regenerated unchanged)
  - TomlFileHandler's `get` and `set` had none, while its other four commands and all seven of IniFileHandler's did
  - GUIDGenerator, SpecialFolders and PrintFormat had none at all
  - PrintFormat's examples carry the placeholder syntax (`{index,alignment:format}`), which its `<format>` description only has room to name
  - Each new example was run against the built app to check it does what it says - `ValidateExamples` (on for every app) only proves they parse

### Versioning

- [x] Common version for all projects in `Directory.Build.props` (`4.0.0.0-dev`); CI overrides it with `-p:Version=...`
  - Help header and `-!` show the full version (e.g. `4.0.0.0-dev`)
- [x] `Directory.Build.props` (`VersionMajor` / `VersionMinor`) is the single source of truth for the major/minor; `ci-build.yml` reads them from it in its setup job
- [x] Confirm the first CI run passes (the setup job now checks out and reads `Directory.Build.props`)

### Tests

- [x] Every app has a test project with snapshot (Snapshooter) tests - help (`-?`) and version (`-!`) for each, and help for each command of the multi-command apps - so a change to the shared help provider shows up in every app
  - `BaseOutputTest` captures `Console` and Spectre's `AnsiConsole` as plain text (200 wide), describes the app under test rather than the test project, and normalises the version, the year and the user profile folder (`{VERSION}`, `{YEAR}`, `{USERPROFILE}`)
  - New test projects: BackgroundTimer, Calendar, FigLetText, PauseN, SpecialFolders, VarList (plus snapshot tests added to GUIDGenerator, Toaster and TomlFileHandler)
  - Output snapshots as well as help: BannerText, PrintFormat, DiskSummary (every style, over a tree with fixed sizes and dates), IniFileHandler, Calendar, FigLetText, GUIDGenerator (from text, so deterministic), TomlFileHandler (`get` / `set` / `delete` / `export`), SpecialFolders (`UserProfile` only, as the other locations vary by machine), PauseN (validation only)
  - To change a snapshot: delete its `.snap` file, run the tests, and review the diff
- [x] Snapshot tests are plain text in CI as well as locally
  - Spectre's profile enrichers spot the build server they're on (GitHub Actions sets `GITHUB_ACTIONS`) and turn ANSI back on over the top of the explicit `Ansi = AnsiSupport.No`, so every help snapshot failed in CI with escape codes in it (`IniFileHandler \u001b[4mremove\u001b[0m`)
  - The test console is now built by `TestConsole.CreatePlain` (in `ConsoleApplications.Tests.Common`) with `Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false }`, shared by `BaseOutputTest` and the consoles the `ConsoleApplications.Common.Tests` command line tests create
  - Reproduce a CI run locally with `GITHUB_ACTIONS=true dotnet test ConsoleApplications.sln`
- [x] `BackgroundTimer.Tests.OutputTests.Purge_verbose_says_what_it_ignores` passes in CI as well as locally
  - It swapped its temp data file path for `{DATAFILE}` *after* `Normalise`, which had already replaced the user's profile folder within that path. CI's temp folder is under the profile (`C:\Users\runneradmin\AppData\Local\Temp`) and this machine's is not (`C:\Temp`), so it only failed in CI. It now replaces the path first, then normalises
  - Reproduce that difference locally by pointing `TEMP` and `TMP` at `%USERPROFILE%\AppData\Local\Temp` for the test run (any snapshot holding a temp path is at risk of it)
- [x] More output snapshots: SpecialFolders (every folder, with fixed paths in place of the machine's - `FolderPaths.Resolve` - so the sorting, `--HideEmptyLocation` and the Standard / Table / Grid writers are covered) and PauseN (a fake `Keyboard`: a key press, polling every `-s`, the timeout, and the text)
  - Found by it: `--HideEmptyLocation` with nothing left to show (e.g. `CommonStartup`, which is empty) crashed in the writers (`Max` of nothing) - it now prints nothing and exits 0
  - Toaster can't have output snapshots: it shows a window rather than writing anything (its argument handling is covered by `Toaster.Tests`)
- [x] Every test class that derives from `BaseOutputTest` is one class per test project (via `partial`) - console output is global, so xunit running separate classes in parallel would mix them up. `BaseOutputTest` now checks this itself (once per test project) and fails with a message saying to use `partial` if a project has two

### CI

- [X] `ci-build.yml` still has the "Copied from WinFormsApplications - needs adjusting" note - review it
- [x] CI publishes every project under `apps\` - BackgroundTimer is no longer a stub
- [x] Least-privilege token: workflow-level `contents: read`, with `contents: write` only on the tag and release jobs (the repo default is now read-only too)
- Actions stay on their major-version tags (`@v7`), not pinned to commit SHAs - a deliberate choice for readability; Dependabot keeps them current
- [x] Actions moved to their Node 24 majors (Dependabot PRs #6-#11): checkout v7, setup-dotnet v6, upload-artifact v7, download-artifact v8, release-changelog-builder v6, create-zip-package v4 - none of their breaking changes touch how `ci-build.yml` uses them
  - [x] Dependabot closed PRs #6-#11 itself once this was on `main` - none left open
- [x] Create GitHub Release is skipped for Dependabot runs (the setup job sets `should_release=false`) - they only ever get a read-only token, so it always failed with a 403
- [x] Checkouts use `persist-credentials: false`; nothing pushes with git
- [x] Dependabot groups all action updates into one weekly PR
- [x] The Create Release step's `body: ${{ steps.build_changelog.outputs.changelog }}` was always empty: the Build Changelog step had no `id: build_changelog` (DNX.Extensions has it - lost in the copy). Every release so far has shipped with an empty body
- [x] Only `main` and `rc/**` release, matching DNX.Extensions' `ci-build.yml` (main publishes, `rc/**` pushes draft, `rc/**` PRs prerelease)
  - `should_release` had defaulted to `true` since the first commit here *and* in WinFormsApplications, so every `feature` / `task` / `spike` push left a draft release behind it and every PR a `-beta` prerelease - and each of those created a `v*` tag as a side effect of `ncipollo/release-action`
- [x] NuGet audit findings fail the CI build: `dotnet restore -warnaserror:NU1902,NU1903,NU1904`
  - Audit only warns, so a newly disclosed advisory used to sit in a green build's restore log unread. Local builds keep them as warnings
  - Verified clean before turning it on - `dotnet list package --vulnerable --include-transitive` reports nothing across the solution
- [x] `dependency-report.yml`: weekly (Mondays, 07:00 UTC) `dotnet list package --deprecated` / `--vulnerable` / `--outdated` to the run summary
  - Covers what audit cannot: merely-outdated packages, and packages abandoned upstream
- [x] Package bumps: PeNet 6.1.2 -> 6.1.3, Tomlyn 2.11.2 -> 2.11.6 (both patches, no code changes), TextCopy 6.2.1 -> 8.0.0 (needed the new `IClipboard` members on the test fake)
- [ ] `Microsoft.Extensions.DependencyInjection` is on `10.0.16`, with `11.0.1` available - left alone deliberately while every project targets `net10.0`, as the `Microsoft.Extensions.*` majors track the runtime. Bump it when the TFM moves to `net11.0`
- Dependabot is deliberately *not* configured for the `nuget` ecosystem - only `github-actions`. A NuGet bump nearly always needs analysis and code changes of its own, so the auto-generated PR gets abandoned. Audit (at restore) and the weekly report give the same signal without the PRs; Dependabot security updates still cover NuGet through the dependency graph, which needs no config
- [x] The phantom `${{ matrix.application }}` is gone from the build job's name, so the required status check on `main` is now `Build - 10.x windows-latest` (one space). The `NoDirectPushAllowed` ruleset was updated to match in the same change
  - A comment above the job name says it is the required check, so the next rename updates the ruleset too rather than leaving PRs waiting for a check that never arrives
- [x] `Publish Apps` logged `Found: $($project_files.count) projects` against a variable that does not exist (`$project_filenames` is the real one), so it always printed a blank count - now `Found: 15 projects`

### Repository security

- [x] `NoDirectPushAllowed` ruleset: nothing reaches `main` without a PR that passed the build and CodeQL. The Admin bypass is "pull requests only" (was "always"), which is what blocks direct pushes
- [x] The approval requirements are off (2026-12-26): `required_approving_review_count` is `0`, with no code owner review, no last-push approval and no extra approval for unattributed changes
  - This entry previously claimed "an admin's own PR merges through the bypass - that is the admin approval". That was wrong. "Pull requests only" bypasses the *other* rules when a change arrives through a PR; it does not bypass the `pull_request` rule's own review requirements
  - With CODEOWNERS making the admin the sole owner of every path, and GitHub forbidding self-approval, the requirement was unsatisfiable: PR #13 had no merge option at all, in the UI or the API, until the approval rules were removed
  - Removing them weakens nothing. An approval rule only restricts accounts that can merge, and `martinsmith1968` is the only collaborator with write access - an outside contributor cannot merge whatever the rules say
- [x] `.github/CODEOWNERS` is advisory now rather than enforced: it auto-requests the admin's review on anyone else's PR, but no longer gates the merge
- [x] CI build is a required status check on `main`
- [x] CodeQL default setup (C#, Actions, Python - weekly, `remote` threat model), so the ruleset's code scanning rule can be satisfied; no open alerts
- [x] Secret scanning, push protection, Dependabot alerts and security updates, private vulnerability reporting all on
- [x] Squash merge only (matches the ruleset), branches deleted on merge
- [x] Fork PR workflows need approval for all outside contributors (was first-time only)
- [x] `ProtectReleaseTags` ruleset: `v*` tags can't be moved or deleted (Admin can bypass, to tidy up old `-ci` / `-beta` tags)
  - Gating releases to `main` / `rc/**` stops new `-ci` / `-beta` tags appearing, so this bypass is now only needed for the backlog of old ones
- [x] `ProtectReleaseCandidateBranches` ruleset: `rc/**` can't be force-pushed or deleted (deletion + non-fast-forward only, so it doesn't demand PRs there). `NoDirectPushAllowed` covers the default branch alone
- [x] Auto-merge and the "Update branch" button are both on - squash auto-merge lands a PR once the Windows build goes green, and a stale branch can be brought up to date without a local rebase
- [x] `.github/SECURITY.md` points at private vulnerability reporting (which was already on, but nothing advertised it) and says what is worth reporting for local console apps
- [x] Topics set (`dotnet`, `csharp`, `console-application`, `cli`, `spectre-console`, `dotnet-10`); the empty wiki is switched off, as docs live in `README.md` and `.docs/`
- [ ] Secret scanning's non-provider patterns and validity checks are still off - the API accepts the PATCH but leaves both `disabled`, so they appear to need GitHub Secret Protection rather than the free secret scanning. Check in the UI whether it can be enabled on a public repo

### IniFileHandler

- [x] Split the single `<command>` positional (Read / Write) into `read` and `write` commands, in line with TomlFileHandler; added `IniFileHandler.Tests`
- [x] `write` now actually saves the file (it used to change the data in memory and never write it back)
- [x] `write` holds an exclusive lock across its read-modify-write (waits up to 5 seconds), so concurrent writes don't lose each other's changes; preserves encoding, line endings, comments and `key=value` style
- [x] Friendly errors for a missing file / key / section, instead of a stack trace or silent empty output (`read` of a missing key now exits 1)
- [x] `delete` (a key), `remove` (a whole section) and `export` (CSV: Section, Key, Value, to the console or `-o` a file) commands
- [x] `write -c|--CreateFile` creates a new file (the folder must exist; no byte order mark)
- [x] `export -t Json`: an object for each section (the global keys under an empty name) of key / value strings
- [x] `delete` / `remove` `-m|--IgnoreMissing` doesn't fail if the key / section is missing (the file is left untouched - `TryUpdateFile`), so they can be repeated safely in scripts
- [x] `ValueExists` / `SectionExists` commands: print nothing, exit 0 if it's there and 1 if not (a missing file is an error rather than a "no"). Command names are case sensitive, like the others

### VarList

- [x] `-s|--search` shows only the variables whose name matches (`*` / `?` wildcards, case ignored; no match is an error, exit 1), and `-f|--format` now chooses between Grid and Table instead of writing both
- [x] The options have descriptions, and the settings derive from `CommonCommandSettings` (so `-@` / `-$` work); the help header has a description and copyright
- [x] Names and values containing `[` / `]` were parsed as markup (and could crash it) - now escaped
- [x] Output snapshots: set sample variables in the process and list them with `-t Process -s VARLISTTEST_*`, so they are the same on every machine

### SpecialFolders

- [x] `-w Grid` crashed ("The number of row columns are greater than the number of grid columns") unless both `-l` and `-i` were given - the header row always had four cells
- [x] An unknown folder name now gives `'x' is not a valid SpecialFolder. Valid values are: ...` (value order, no `''` or `Nullable`1`): the shared `AlternateSpellingEnumConverter` throws `InvalidArgumentValueException`, which `CommonCommandApp.GetErrorMessage` shows on its own

### BackgroundTimer

- [x] Implemented as a .NET version of the C++ [Stopwatch](https://github.com/martinsmith1968/NativeWindowsConsoleApplicationsCPP/blob/master/.docs/Stopwatch.md), with the timers kept in a JSON file (`BackgroundTimer.json` in the local application data, or `--df|--DataFileName`) instead of a delimited text one
  - Commands: `start` (`-f` force, `-q` quiet), `stop`, `cancel`, `elapsed`, `pause`, `resume`, `list` (`-o Display|Csv|Json|Custom`, `--fmt`, `-s` sort, `-r`) and `purge` (`-d` days / `-H` hours, `-s` state)
  - Elapsed time formats with `{name}` `{action}` `{state}` `{days}` `{hours}` `{minutes}` `{seconds}` and `%Y-%m-%d %H:%M:%S` style codes for the start time; the zero units at the start are left off the default wording, as the original did
  - Every command that changes the file holds an exclusive lock from reading to writing, so scripts running commands at the same time don't lose each other's changes
  - Changes from the original: the start time shown is when the timer was first started (the original reset it on each resume); pausing a paused timer, and resuming a running one, are errors (`-i` to ignore) - the original never noticed; `pause` shows its elapsed time once, not twice; names are not case sensitive; the options are named in this repo's style (`-q`, `-s`, `-e`, `-a`, `-i`, `--df`) as Spectre only allows single letter short names
  - 95 tests, with the clock replaced (`Clock.Now`) so that timers can be given an exact length

### GUIDGenerator

- [x] `-m Sequential` returns the same GUID every time, so the mode does nothing: `SequentialGUIDGenerator.Generate()` increments a local copy of `_previous`'s bytes and returns a new `Guid` from it, but never assigns back to `_previous`
  - `-m Sequential -c 5` prints one value five times
  - `Generated_guids_are_valid_and_unique` is now a `[Theory]` over every `-m` mode
- [x] `-m EntityFramework` builds on `new Guid()`, which is `Guid.Empty` rather than a new GUID, so 10 of the 16 bytes are always zero and only the ticks vary (`00000000-0000-0000-0699-08df594a37f4`)
  - The algorithm it cites overwrites the last 6 bytes of a *random* GUID, so this is presumably meant to be `Guid.NewGuid()`
  - `-m NHibernate` does the same job correctly, and is worth comparing against
- [x] `--ShowHeader` shows a line above the output (`Generated 3 GUIDs (Sequential)`, or `... from text`); it now defaults to off, as a header in piped output would break scripts that read the GUIDs
- [x] `--CopyToClipboard` copies the output (without the header) via TextCopy (its `IClipboard`, so tests use a fake)
  - TextCopy 8 widened `IClipboard` with images (`byte[]` png) and file lists; the app only copies text, so `FakeClipboard` throws `NotSupportedException` for those eight members rather than pretending to support them
- [x] The GUIDs are generated once, up front (the lazy sequence used to be enumerated twice, so the ones printed weren't the first ones generated)

### ExeInfo

- [x] `ExeInfo <file> [-t Basic|Imports|Exports|Hashes|Resources]...` - tables of the Portable Executable details of an .exe or .dll; `-t` can be given more than once (shown in the order given), and Basic is the default
  - `Basic` uses `PEReader` / `FileVersionInfo`; the rest use PeNet
  - [x] The explicit `System.Security.Cryptography.Pkcs` reference is gone: PeNet 6.1.3 depends on 11.0.1 itself, which fixes the vulnerabilities that made 6.1.2 need the override. Keeping the old pin at `10.0.16` became an NU1605 downgrade
  - Tests read `Fixtures\sample.dll`, a small PE file built by `Fixtures\make_sample_pe.py` (so the contents, and the snapshots, are the same on every machine) - 82 tests
- [x] `DisplayError` now escapes its message - one containing `[` (e.g. a list of valid values) crashed the app with an unhandled markup exception
- [x] Help lists the valid values of an option that can be given more than once (an enum array), not just a single enum
- [x] `-t Signature`: the embedded Authenticode signature (subject, issuer, serial number, thumbprint, validity, signing time, and whether it matches the file) and whether the file is signed by a catalog (`CatalogSignature`, `CryptCATAdmin` over P/Invoke - so `notepad.exe` shows its catalog)
  - "Matches the file" is the hash check only: whether the certificate is trusted needs the chain and perhaps a revocation check over the network, so it isn't done
- [x] `-t DotNet`: assembly name, version, culture, public key token and strong name, target framework, runtime version and flags, module id, and the referenced assemblies (via `System.Reflection.Metadata`); a file that isn't managed says so
- [x] More than one file, and wildcards (`*` and `?` in the file name): each is handled in turn and shown under its name - a heading for `Display`, a `File` column for `Csv`; a file that isn't a PE file is reported on stderr and skipped (exit code 1)
- [x] `-o|--OutputType Display|Csv` - CSV has a block (its own header) for each table, rows starting with the table name (and the file name, if more than one); the CSV writer is now shared (`ConsoleApplications.Common.Services.Csv`, a thin wrapper over CsvHelper, also used by IniFileHandler's export)
- [x] `-o Json`: an array with an object for each file (`file`, `tables`); a table has `title`, `columns` and `rows`, each row an object keyed by the column headings. Always an array, whatever the number of files; values are the text shown, so numbers are strings
- [x] `-o Xml`: `<files><file name=...><table title=...><row><cell column=...>` - always a `file` element for each file, whatever the number; the heading is an attribute as it is not always a valid element name, and characters XML can't hold are dropped
- [x] CSV is guarded against spreadsheet formula injection: a value starting `=`, `+`, `-`, `@`, a tab or a CR is written as text, with a `'` in front (`CsvInjection.Escape`, in the shared `Csv` writer - so IniFileHandler's export too). Note this includes a negative number like `-1`, which becomes `'-1`
- [x] Wildcards in the folder part (`src\*\bin\*.exe`) and `**` for sub folders to any depth, none included (`bin\**\*.dll`); links to folders aren't followed by `**`, and a file found more than one way is shown once
- [x] DiskSummary `-t|--OutputType Display|Csv|Json|Xml` (`-o` was already taken by `--OrderBy`, so `-t` rather than ExeInfo's `-o`) - sizes in bytes (`SizeOnDiskBytes` too with `--size-on-disk`); Csv is a header and a row per folder via the shared `Csv` writer, Json an array of objects, Xml `<folders><folder name=...>` (ISO 8601 dates)
- [x] `-t Sections` is a type of its own - `Basic` is now only the properties table. With no `-t` the default is both, so the default output is unchanged

### DiskSummary

- [x] `space` command: Table (top 3 largest highlighted red), Breakdown and Barchart styles; order by Name / TotalSize, descending, optional totals row
- [x] Size on disk (cluster-rounded) as well as file length: `--size-on-disk` adds a `Size on Disk` column (the charts show it instead), `-o SizeOnDisk` orders by it; an estimate - it doesn't allow for compression, sparse files or tiny files NTFS keeps in the file table (`ClusterSize` asks the volume, falling back to 4096)
- [x] The number of highlighted folders is an option: `-n|--HighlightCount` (default 3, 0 for none)

### TomlFileHandler

- [x] `delete` (`-n` a key, or just `-s` a whole section; a missing one exits 1 and leaves the file alone) and `export` (`-t JSON|INI`, default JSON; `-o` a file, `--overwrite`)
  - INI has no arrays, so they are `key[0]=` ...; an array of tables is `[name[0]]` ...
  - `delete` of an array element (`-i`) is not supported
- [x] Tests for the Spectre command layer: help for every command, and `get` / `set` / `delete` / `export` output
- [x] `get` of a missing key (or section) printed `Tommy.TomlLazy` and exited 0 - now reports "Key not found" and exits 1
- [x] `ValueIndex` tidied: an element that isn't there is "Key: ports[5] not found" (it used to be an exception), an index on a non-array is a plain error, and `get` / `ValueExists` allow a negative index (from the end) while `set` rejects it
- [x] `delete -m|--IgnoreMissing`, `set -c|--CreateFile` and `ValueExists` / `SectionExists`, to match IniFileHandler (see there)
- [x] `get` of a missing key now says which section ("Key: nope not found in section database"), as `delete` already did
- [x] `CommonHelpProvider` header printed "Copyright © Copyright © ..." (fixed)

### TextViewer

- [x] `TextViewer <filename> [-n|--LineNumbers] [-t|--Tabs <n>]` - a full screen, scrollable, read-only viewer, built on Terminal.Gui
  - Uses the `Terminal.Gui.Editor` control (read-only, line number gutter, tab width, word wrap, find) rather than Terminal.Gui's own `TextView`, which 2.6.0 marks obsolete in its favour
  - **Alpha**: `Terminal.Gui.Editor` is `2.5.7`, and depends on an older Terminal.Gui (2.4.17) than the one referenced (2.6.0) - watch for API changes when updating either
  - `System.Text.Json` is pinned to `11.0.1`, as Terminal.Gui's own `11.0.0` has known vulnerabilities (NU1903)
  - A native `libonigwrap.dll` (Onigwrap, a dependency of `TextMateSharp`, which the Editor package brings in) is published next to the single-file exe; nothing here uses it (syntax highlighting uses the Editor's own definitions), so it can be ignored unless the TextMate engine is adopted - it would then need bundling (`IncludeNativeLibrariesForSelfExtract`)
- [x] Ctrl+F opens a modal Find dialog (text, Match case, Next / Previous / Close); Enter searches from the text box or the check box; the last search is remembered, and F3 / Shift+F3 repeat it once the dialog is closed (searches wrap round)
- [x] Menu bar (F10 / Alt+letter): File (Quit), Search (Find, Next, Previous), Options (Line Numbers, Word Wrap, Tab Width 2 / 4 / 8)
- [x] When the input or output is redirected the file is written out instead (tabs expanded, optional line numbers) - so it can be tested, and used like `type`
- [x] Ctrl+Home / Ctrl+End are handled by the viewer: the Editor extends an existing selection (e.g. the last find match) when jumping to the start / end, instead of clearing it
- [x] Tests (`TextViewer.Tests`): help / version / redirected-output snapshots, and the real window driven headless (Terminal.Gui's ANSI driver and input injector - `ViewerSession`): scrolling, tab width, line numbers, the menu, the Find dialog and F3 / Shift+F3
  - The steps of a test are run from a chain of timers, not `Invoke`, as only timers keep running inside a modal dialog's loop
- [x] Syntax highlighting: `-s|--Syntax Auto|None|<language>` (on by default: `Auto` goes by the file extension; `None` switches it off), an Options menu toggle, and the language in the status bar
  - Uses the Editor's built-in xshd definitions (`HighlightingManager`): C#, JavaScript, HTML, CSS, C++, Go, Java, PowerShell, Python, TSQL, VB, XML, MarkDown, Json and XmlDoc. The TextMate engine (and its native `libonigwrap.dll`) isn't used, so nothing needs bundling for it
  - Tests compare the colours of cells on the headless screen (a keyword, comment and string against an identifier)
- [x] `-l|--Line` and `-c|--Column` start the cursor at that (1 based) line and column, both defaulting to 1; out of range values are clamped to the end of the file / line, and below 1 is an error
  - The caret is set again once the viewer is running (`app.Invoke`), as setting it before the first layout doesn't scroll to it
  - The column is a character position, not a screen column, so a tab counts as one
- [x] Go to Line (Ctrl+G): a dialog taking `line` or `line:column` (1 based; past the end goes to the end; anything else is refused and the dialog stays open). `LinePosition.TryParse` is the parser. Ctrl+G is handled in the editor's `KeyDown`, as a menu item's key only works while the menu is in use
- [x] `-f|--Follow` (Shift+F, Options > Follow): starts at the end and adds what is written to the file, polled every 500 ms (`ViewerOptions.PollInterval`)
  - `TailReader` remembers the byte position and keeps a `Decoder` (so a character split between two reads, and a UTF-16 file, come out right); a file that gets shorter is read again from the start
  - A deleted file isn't an error (it used to end the viewer with "Could not find file"): `TailUpdate.Missing`, shown as `[file deleted]`, and a file that comes back is read again from the start as a new one (so a longer replacement isn't mistaken for an append). A file that is locked for the moment is skipped until the next poll
  - Following stops when the caret leaves the end of the text (`StopFollowingIfMovedAway`), so reading back up the file isn't fought; Ctrl+End doesn't stop it
  - Not for redirected output (the file is just written out), nor for text from standard input
- [x] Standard input: no filename with text piped in, or `-`
  - Spectre can't take a lone `-` as an argument, so `Program` swaps it for the `<stdin>` token (not a possible filename) before parsing (`StandardInput.Translate`)
  - Read in full first (`StandardInput.ReadAll`), then `ConsoleKeyboard.Reattach` makes `CONIN$` the standard input handle again so Terminal.Gui gets keys from the console, not the end of the pipe. Checked by starting the exe in a hidden console with text piped in - it comes up and stays running - but **not driven by keys**, as nothing here can type into a console
  - `StandardInput`'s members are replaceable, so the tests never touch the real standard input
- [x] Standard input is streamed as it arrives (`ping -t x | TextViewer`): `TextSource.FromStream` reads it, in chunks, on a background task; what arrives is coalesced and added by the viewer's loop (`Enqueue` / `Drain` / `app.Invoke`). The view stays put unless following (`-f`, Shift+F, which now work for piped text too); `[receiving]` / `[end of input]` in the status bar; a broken pipe is just the end
  - The pipe is opened before the keyboard is reattached (`StandardInput.Open`, then `ReattachKeyboard`) - the reader keeps its own handle
  - Found by the tests: inserting at the end carried the caret along with it (so a piped view started at the end) and dropped a find selection; `Apply` now puts both back unless following
  - Tests use `ControlledReader` (a pipe stand-in the test pushes into, ends, or breaks) and `ViewerSession.Wait()`. A real pipe was tried too: `ping -n 5 127.0.0.1 | TextViewer` is up while ping runs, and still up after it ends
- [x] `-e|--Encoding Auto|<name>|<code page>`: how the text is read (`EncodingSelector`: Auto = byte order mark, else UTF-8, as before; the code pages provider is registered so `windows-1252` and the DOS pages work)
  - `TailReader` takes the encoding (and `SetEncoding` + `ReadAll` reads the file again as another); text added to a followed file is decoded the same way. `StandardInput.Open` takes it too
  - Options > Encoding... (`EncodingDialog`) reads the file again as another encoding, keeping the line and column - a file only, as piped in text is already text
  - The status bar shows the encoding only when it isn't UTF-8 - showing "utf-8" always pushed the `[match n of m]` note off the end of a 100 column status bar
  - Not done: choosing from a list (the dialog takes a name), and remembering a choice per file extension
- [x] Copy to the clipboard: Ctrl+C (and Edit > Copy / Select All, Ctrl+A) puts the selection on the clipboard exactly as it is in the text; the status bar says how much was copied, or why not
  - Handled by the viewer rather than the Editor's own Ctrl+C (also bound), so the behaviour and messages are the viewer's own, and the tests can give it a `FakeClipboard` - the headless driver's clipboard is the real Windows one, which a test must never write to
  - A clipboard that throws (it is held by another program) is a message, not the end of the viewer
  - **Not verified against the real clipboard**: the clipboard isn't reachable from the session this was built in (even reading it failed), so the real `WindowsClipboard` path has only been seen through the fake. Worth a Ctrl+C and a paste by hand
- [ ] Follow for redirected output (`TextViewer -f file > out`, like `tail -f`)
- [ ] Verify by eye with real keys: piped text in Windows Terminal and conhost (the keyboard reattach), and follow with a busy log
- [ ] Syntax highlighting for more languages (INI, TOML, YAML, batch, log files, ...): the Editor has no definitions for them, so they would need xshd files of our own, or the TextMate engine
- [ ] Syntax highlighting: look at the colours in a real terminal (the Editor maps its theme to the terminal's palette)
- [ ] Large files: the whole file is read into memory (`Editor.LoadAsync` streams it in, and could be used to keep the UI responsive while it loads)
- [ ] Verify by eye in a real terminal (Windows Terminal, conhost): colours, mouse wheel and scroll bar, resizing, the menu's check boxes
- [x] Find: **Whole word** and **Regex** check boxes (with Match case), "Match 3 of 17" in the dialog and `[match 3 of 17]` in the status bar (while that match is still selected), and every match in view highlighted
  - The editor does the work: setting `Editor.SearchStrategy` (from `SearchStrategyFactory.Create`) shows all hits in view (`SearchHitRenderer`) and drives `FindNext` / `FindPrevious`; `FindAll` over a snapshot counts them, up to `FindRunner.CountLimit` (10,000, shown as `10000+`)
  - A regular expression is checked (`new Regex`) before the editor is given it, as an invalid one would throw every time the highlights are drawn
  - The editor handles F3 / Shift+F3 itself (finding the right match, but not saying which), so the viewer takes them in the editor's `KeyDown` and goes through `FindRunner`
  - The match count is taken when you search, and isn't updated as text arrives (piped in text, or a followed file)
- [ ] Choose the current match's highlight colour (it is the editor's `Highlight` role now)
- [ ] Find: counting a very large file for every F3 scans all of it (up to the limit of matches) - move it off the UI thread if it proves slow
- [x] Find: Alt+M / Alt+W / Alt+R tick the check boxes without taking the focus from the text box (the dialog handles the keys itself, rather than letting the hotkey move the focus to the box, which swallowed what was typed next); Tab to a box and Space is unchanged
### Toaster (see `apps/Toaster/Todo-Toaster.md` for detail)

- [ ] Verify by eye: animations, text contrast, alignment, mixed-DPI monitors
- [ ] Stress-test the host start-up / shutdown race
- [ ] Cap stack height and toast height
- [ ] `-s 0` toasts never expire and have no "dismiss all"
- [ ] Help / error output from a `WinExe` console

### Enhancements

- [ ] Add legacy apps
  - [X] TaskbarAlert - Superceded by Toaster
  - [x] PEInfo - now ExeInfo (see below)
  - [ ] ExcelEd - Command line Excel file editor / builder
