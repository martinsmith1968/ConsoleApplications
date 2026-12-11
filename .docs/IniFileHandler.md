# IniFileHandler

## Overview

Reads or writes a key's value in a section of an INI file.

## Version

[//]: # (APP_LATESTVERSION)

> IniFileHandler -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> IniFileHandler -?

```text
IniFileHandler v4.0.0.0-dev -

DESCRIPTION:
Reads or writes a key's value in a section of an INI file

USAGE:
    IniFileHandler <command> [OPTIONS]

ARGUMENTS:
    <command>    The Command to execute

OPTIONS:
    -f, --FileName       The file name to access
    -s, --SectionName    The Section name to access
    -k, --KeyName        The Key name to access
    -v, --Value          The Value to get / set
    -h, -?, --help       Prints help information

OPTIONS FILES:
    Defaults can be set in IniFileHandler.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```
