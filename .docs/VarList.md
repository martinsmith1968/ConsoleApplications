# VarList

## Overview

Lists environment variables, with search and sort, output as a table or grid.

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
VarList v4.0.0.0-dev -

USAGE:
    VarList [OPTIONS]

OPTIONS:
                      DEFAULT
    -s, --search
    -o, --order       Name       Values: None, Name, Value
    -t, --target      User       Values: Process, User, Machine
    -f, --format      Grid       Values: Grid, Table
    -h, -?, --help               Prints help information
    -!, --version                Prints version information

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

### Machine variables, ordered by value

```text
> VarList -t Machine -o Value
```

## Notes

- `-t` is the set of variables: `Process`, `User` (the default) or `Machine`; `-o` orders them by `Name` or `Value`
- `--search` and `--format` are accepted but ignored for now - it always writes a table and a grid of every variable
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
