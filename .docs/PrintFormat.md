# PrintFormat

## Overview

Formats a .NET composite format string against supplied arguments.

## Version

[//]: # (APP_LATESTVERSION)

> PrintFormat -!

```text
4.1.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> PrintFormat -?

```text
PrintFormat v4.1.0.0-dev -

DESCRIPTION:
Formats a .NET composite format string against supplied arguments

USAGE:
    PrintFormat <format> <arguments> [OPTIONS]

ARGUMENTS:
    <format>       The Format string to use - each placeholder is {index,alignment:format} (see the examples)
    <arguments>    The format arguments

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    PrintFormat "{0} is {1}" Bob 5
    PrintFormat "{0,20} | {1,-20}" right left
    PrintFormat "{0,-10}{1,8:N2}" Widget 1234.5
    PrintFormat "{0:N2} / {1:yyyy-MM-dd}" 1234.5 2026-12-25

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

### Aligned columns

Alignment is a width after a **comma**, before any format: positive pads on the left (right aligned), negative
pads on the right (left aligned).

```text
> PrintFormat "{0,-10}{1,8}" Widget 1234.5
Widget      1234.5

> PrintFormat "{0,-10}{1,8:N2}" Widget 1234.5
Widget    1,234.50
```

## Notes

- The format is a .NET composite format string: `{0}`, `{1}` ... are the arguments, with an optional alignment after a comma and an optional format after a colon - `{index,alignment:format}`, as in `{1,8:N2}`
- A width after the colon is **not** alignment, it is a format string, and nothing pads: `{0:20}` leaves a text argument exactly as it was (text ignores format strings), and turns the number `5` into `25` (in a custom numeric format, `2` is a literal and `0` is a digit placeholder). Use `{0,20}` to pad
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
