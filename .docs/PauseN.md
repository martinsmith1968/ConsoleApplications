# PauseN

## Overview

A simple app to pause batch execution with a timeout.

## Version

[//]: # (APP_LATESTVERSION)

> PauseN -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> PauseN -?

```text
PauseN v4.0.0.0-dev - A simple app to pause batch execution with a timeout
Copyright © 2004-2026 Martin Smith

USAGE:
    PauseN [seconds] [OPTIONS]

ARGUMENTS:
    [seconds]    How long to wait (in seconds) before continuing

OPTIONS:
                                               DEFAULT
    -t, --text                                 Press any key to continue (or wait [#TimeoutSeconds#] seconds) . . .    The text to display
    -s, --sleep                                100                                                                     How long to wait (in milliseconds) between keypress checks
    -@, --ignore-default-arguments-file +/-                                                                            Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                                                                              Control whether to read the Local arguments file (if present)
    -h, -?, --help                                                                                                     Prints help information
    -!, --version                                                                                                      Prints version information

EXAMPLES:
    PauseN
    PauseN 5
    PauseN 10 -t "Pausing for [#TimeoutSeconds#] seconds..."

OPTIONS FILES:
    Defaults can be set in PauseN.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Wait for a key press

```text
> PauseN
```

### Wait for a key press, or for 5 seconds

```text
> PauseN 5
```

### Use your own message

```text
> PauseN 10 -t "Pausing for [#TimeoutSeconds#] seconds..."
```

## Notes

- `[#TimeoutSeconds#]` in the text is replaced with the number of seconds
- `-s` is how often (in milliseconds) the keyboard is checked
- The output is interactive, so it is not shown here
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
