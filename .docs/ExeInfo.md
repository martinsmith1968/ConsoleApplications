# ExeInfo

## Overview

Shows the details of Windows executables or DLLs (Portable Executable files), as tables - or as CSV.

E.g. The basic details - headers, sections and version - which is what you get if you don't ask for anything else

```cmd
ExeInfo app.exe
```

E.g. The functions a file imports from other DLLs, or exports

```cmd
ExeInfo app.exe -t Imports
ExeInfo kernel32.dll -t Exports
```

E.g. Several kinds of information at once - the `-t|--InfoType` option can be given more than once, and they are shown in the
order given

```cmd
ExeInfo app.exe -t Basic -t Hashes -t Resources
```

E.g. Every file that matches a wildcard - each is handled in turn, and shown under its name

```cmd
ExeInfo bin\*.dll -t Imports
ExeInfo app.exe helper.dll -t Hashes
```

E.g. As CSV, for use in other tools

```cmd
ExeInfo bin\*.dll -t Imports -o Csv > imports.csv
```

The kinds of information are

| InfoType    | Shows                                                                                                                    |
|-------------|--------------------------------------------------------------------------------------------------------------------------|
| `Basic`     | Type, machine, subsystem, compile time, characteristics, versions, whether it is .NET, the PDB, the version details, and a table of the sections |
| `Imports`   | Each imported function and the DLL it comes from (including delay loaded imports, and imports by ordinal as `#<ordinal>`) |
| `Exports`   | Each exported function with its ordinal and address - and the function it is forwarded to, if it is a forwarder           |
| `Hashes`    | MD5, SHA-1 and SHA-256 of the file, the import hash (ImpHash) if it imports anything, and the type reference hash for a .NET assembly |
| `Resources` | The version information, and a list of the resources (type, name, language, size)                                         |

Wildcards

- `*` matches any number of characters and `?` a single one, in the file name only - not the folder, and sub folders are
  not searched. The folder, if there is one, is shown as it was typed
- Several files can be given, each of which can have a wildcard. Every file is handled once, in the order given (and in
  file name order for the files a wildcard finds)
- If a wildcard is used - or more than one file is given - the output says which file each part is about: a heading above each
  file's tables for `Display`, and a `File` column for `Csv`. This is so even if a wildcard finds only one file, so the layout
  doesn't depend on how many files there happen to be
- A file that isn't a PE file is reported (on the error stream) and skipped, and the others are still shown. The exit code is 1
- A wildcard that matches nothing is an error

CSV

- Each table is a block of its own - a header row, then a row for each row of the table, from every file - with the blocks
  separated by a blank line. The tables have different columns, so each block has its own header
- Every row starts with the name of its table (`Basic`, `Sections`, `Imports`, `Exports`, `Hashes`, `Version information`
  or `Resources`) so that it can be told apart from the others - and, when the file is included, the file name comes before that
- Fields are quoted where they contain a comma, a quote or a line break, as per RFC 4180
- A value that starts with `=`, `+`, `-`, `@`, a tab or a carriage return is written with a `'` in front of it (and quoted), so a
  spreadsheet shows it as text instead of running it as a formula - the values come from the files, which could contain anything.
  The `'` is also put before a plain negative number such as `-1`
- Errors are written to the error stream, so they never get mixed into the CSV

Notes

- `Basic` is read using the .NET `PEReader` and `FileVersionInfo`; the rest use [PeNet](https://github.com/secana/PeNet)
- The compile time is shown as "Not recorded" for a reproducible build (which .NET and recent Windows builds are), as the
  header holds a hash in place of the time

## Version

[//]: # (APP_LATESTVERSION)

> ExeInfo -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> ExeInfo -?

```text
ExeInfo v4.0.0.0-dev - Shows the Portable Executable details of a Windows .exe or .dll - headers, imports, exports, hashes and resources
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Shows the details of Windows executables or DLLs

USAGE:
    ExeInfo <files> [OPTIONS]

ARGUMENTS:
    <files>    The executables or DLLs to show the details of - the file name can include the wildcards * and ?, to show every file that matches

OPTIONS:
                                               DEFAULT
    -t, --InfoType                                        The kind of information to show - can be given more than once, and is shown in the order given (Default: Basic). Values: Basic, Imports,
                                                          Exports, Hashes, Resources
    -o, --OutputType                           Display    How to show the information: as tables to read, or as CSV to use in other tools. Values: Display, Csv
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information
    -!, --version                                         Prints version information

EXAMPLES:
    ExeInfo app.exe
    ExeInfo app.exe -t Imports
    ExeInfo kernel32.dll -t Basic -t Exports -t Hashes
    ExeInfo bin\*.dll -t Imports -o Csv

OPTIONS FILES:
    Defaults can be set in ExeInfo.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```
