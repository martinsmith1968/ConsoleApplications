# SpecialFolders

## Overview

Lists Windows special folder names and their resolved paths.

## Version

[//]: # (APP_LATESTVERSION)

> SpecialFolders -!

```text
4.1.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> SpecialFolders -?

```text
SpecialFolders v4.1.0.0-dev -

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
    -!, --version                            Prints version information

VALUES:
    [name]    Desktop, Programs, MyDocuments, Personal, Favorites, Startup, Recent, SendTo, StartMenu, MyMusic, MyVideos, DesktopDirectory, MyComputer, NetworkShortcuts, Fonts, Templates,
              CommonStartMenu, CommonPrograms, CommonStartup, CommonDesktopDirectory, ApplicationData, PrinterShortcuts, LocalApplicationData, InternetCache, Cookies, History, CommonApplicationData,
              Windows, System, ProgramFiles, MyPictures, UserProfile, SystemX86, ProgramFilesX86, CommonProgramFiles, CommonProgramFilesX86, CommonTemplates, CommonDocuments, CommonAdminTools,
              AdminTools, CommonMusic, CommonPictures, CommonVideos, Resources, LocalizedResources, CommonOemLinks, CDBurning

EXAMPLES:
    SpecialFolders
    SpecialFolders UserProfile
    SpecialFolders -s Name -w Table --HideEmptyLocation

OPTIONS FILES:
    Defaults can be set in SpecialFolders.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### List every special folder (output varies by machine, so is not shown)

```text
> SpecialFolders
```

### Just one

```text
> SpecialFolders UserProfile
```

### A table, sorted by name, hiding folders with no location

```text
> SpecialFolders -w Table -s Name --HideEmptyLocation
```

### With line numbers and the folder ids, as a grid

```text
> SpecialFolders -w Grid -l -i
```

## Notes

- An unknown name lists the valid ones
- `-s` sorts by `Id` (the default), `Name` or `Location`; `-w` is `Standard`, `Grid` or `Table`
- `-c` stops the folder names being aligned
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
