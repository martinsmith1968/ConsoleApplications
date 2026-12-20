# PrintFormat

## Overview

Formats a .NET composite format string against supplied arguments.

## Version

[//]: # (APP_LATESTVERSION)

> PrintFormat -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> PrintFormat -?

```text
PrintFormat v4.0.0.0-dev -

DESCRIPTION:
Formats a .NET composite format string against supplied arguments

USAGE:
    PrintFormat <format> <arguments> [OPTIONS]

ARGUMENTS:
    <format>       The Format string to use
    <arguments>    The format arguments

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

OPTIONS FILES:
    Defaults can be set in PrintFormat.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Fill in a format string

```text
> PrintFormat "{0} is {1}" Bob 5
Bob is 5
```

### Numeric and date formats

```text
> PrintFormat "{0:N2} / {1:yyyy-MM-dd}" 1234.5 2026-12-25
1,234.50 / 2026-12-25
```

## Notes

- The format is a .NET composite format string: `{0}`, `{1}` ... are the arguments, with an optional format after a colon (`{0:N2}`)
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
