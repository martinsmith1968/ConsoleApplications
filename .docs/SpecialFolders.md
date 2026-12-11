# SpecialFolders

## Overview

Lists Windows special folder names and their resolved paths.

## Version

[//]: # (APP_LATESTVERSION)

> SpecialFolders -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> SpecialFolders -?

```text
SpecialFolders v4.0.0.0-dev -

DESCRIPTION:
Lists Windows special folder names and their resolved paths

USAGE:
    SpecialFolders [name] [OPTIONS]

ARGUMENTS:
    [name]    The Special Folder to show

OPTIONS:
                                 DEFAULT
    -c, --CollapseNames +/-                  Collapse the Folder Names (Do not align)
    --HideEmptyLocation +/-                  Hide the Item with an empty folder location
    -s, --SortBy                 Id          Sort the results. Values: Id, Name, Location
    -w, --Writer                 Standard    The output writer to use. Values: Standard, Grid, Table
    -l, --ShowLineNumbers +/-                Show line numbers in the output ?
    -i, --ShowFolderId +/-                   Show the internal Special Folder Id in the output ?
    -h, -?, --help                           Prints help information
    -!, -v, --version                        Prints version information

OPTIONS FILES:
    Defaults can be set in SpecialFolders.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```
