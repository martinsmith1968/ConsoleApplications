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

OPTIONS FILES:
    Defaults can be set in GUIDGenerator.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```
