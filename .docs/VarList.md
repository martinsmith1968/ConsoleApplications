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
    -o, --order          Name       Values: None, Name, Value
    -t, --target         User       Values: Process, User, Machine
    -f, --format         Grid       Values: Grid, Table
    -h, -?, --help                  Prints help information
    -!, -v, --version               Prints version information

OPTIONS FILES:
    Defaults can be set in VarList.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```
