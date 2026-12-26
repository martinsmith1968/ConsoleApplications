# VarList

## Overview

Lists environment variables, with search and sort, output as a grid or table.

## Version

[//]: # (APP_LATESTVERSION)

> VarList -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> VarList -?

```text
VarList v4.0.0.0-dev - Lists environment variables, with search and sort
Copyright © 2004-2026 Martin Smith

USAGE:
    VarList [OPTIONS]

OPTIONS:
                                               DEFAULT
    -s, --search                                          Only show the variables whose name matches this - * matches any number of characters and ? a single one, and case is ignored
    -o, --order                                Name       The property to order the variables by. Values: None, Name, Value
    -t, --target                               User       The set of variables to list. Values: Process, User, Machine
    -f, --format                               Grid       How to show the variables: as a plain grid, or as a table with borders. Values: Grid, Table
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information
    -!, --version                                         Prints version information

EXAMPLES:
    VarList -s JAVA*
    VarList -t Machine -o Value -f Table

OPTIONS FILES:
    Defaults can be set in VarList.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### List the environment variables (output varies by machine, so is not shown)

```text
> VarList
```

### Only the variables whose name starts with JAVA (output varies by machine, so is not shown)

```text
> VarList -s JAVA*
```

### Machine variables, ordered by value, as a table

```text
> VarList -t Machine -o Value -f Table
```

## Notes

- `-t` is the set of variables: `Process`, `User` (the default) or `Machine`; `-o` orders them by `Name` or `Value`
- `-s` matches the variable name only (not the value): `*` is any number of characters, `?` a single one, and case is ignored. A search that matches nothing is an error (exit code 1)
- `-f Grid` (the default) is plain columns, `-f Table` has borders; each is written once
- Names and values that contain `[` or `]` are shown as they are
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
