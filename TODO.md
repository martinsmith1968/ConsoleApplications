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

- [ ] Spectre Console option ordering
  - --ignore-default / local need to sort to the bottom of user options
  - `-?`, `-@`, `--help` need to sort to the bottom of all options
    - NOTE: Can override `GetOptions`, but needs reimplementing as it does a Fetch and then a render, all using internal / private classes
- [ ] Implement --ignore-default / local
- [ ] Help grid is always padded to 100% width

### Enhancements

- [ ] Add legacy apps
  - [ ] TaskbarAlert
  - [ ] PEInfo
