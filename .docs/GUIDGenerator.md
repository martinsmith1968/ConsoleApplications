# GUIDGenerator

## Overview

Generates one or more GUID values.

## Version

[//]: # (APP_LATESTVERSION)

> GUIDGenerator -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> GUIDGenerator -?

```text
GUIDGenerator v4.0.0.0-dev -

DESCRIPTION:
Generates one or more GUID values

USAGE:
    GUIDGenerator [OPTIONS]

OPTIONS:
                                         DEFAULT
    -c, --Count                          1           How many GUID values to generate
    -t, --Text                                       The text lines to use
    -m, --Mode                           Standard    The GUID generation mode. Values: Standard, Sequential, EntityFramework, NHibernate
    -a, --CaseConversionType             None        Convert the case of the generated GUID text. Values: None, Upper, Lower
    -f, --fmt, --Format                              A GUID format specifier: N (digits only), D (hyphens), B (braces), P (parentheses) or X (hex values). Defaults to D
    -d, --display, --DisplayText         {GUID}      The text to show for each GUID. Use {GUID} for the GUID and {INDEX} for the item number. {GUID} is added at the end if omitted
    -e, --Delimiter                                  The delimiter written between each item. Defaults to a new line
    --ShowHeader +/-                                 Show a header above the output, saying how many GUIDs were generated and how
    -b, --copy, --CopyToClipboard +/-                Copy the output to the clipboard as well as showing it
    -h, -?, --help                                   Prints help information
    -!, --version                                    Prints version information

EXAMPLES:
    GUIDGenerator -c 5
    GUIDGenerator -f N -a Upper
    GUIDGenerator -c 3 -m Sequential -d "{INDEX}: {GUID}"

OPTIONS FILES:
    Defaults can be set in GUIDGenerator.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### A GUID made from some text - the same text always gives the same GUID

```text
> GUIDGenerator -t hello -f N --ShowHeader
Generated 1 GUID from text
2a40415d4bbc762ab9719d911017c592
```

### Several, numbered and in upper case

```text
> GUIDGenerator -t one -t two -d "{INDEX}: {GUID}" -a Upper
1: 295D7CF9-1B94-1BFB-2FDA-B0874906AB82
2: 15F7A9B8-B6DB-D54F-C56E-7783C6820A61
```

### Five sequential GUIDs, copied to the clipboard as well (output varies)

```text
> GUIDGenerator -m Sequential -c 5 -b
```

## Notes

- Modes: `Standard` (random), `Sequential` (each is the previous plus one, in SQL Server order), `EntityFramework` and `NHibernate` (time based, so they sort in the order created)
- `-f` takes a .NET GUID format: `N` digits only, `D` hyphens (the default), `B` braces, `P` parentheses, `X` hex values
- `{GUID}` is added to the end of the display text if it is left out
- `--ShowHeader` is off by default so the output can be piped. `-b` copies exactly what is shown (without the header)
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
