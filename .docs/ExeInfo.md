# ExeInfo

## Overview

Shows the details of Windows executables or DLLs (Portable Executable files), as tables - or as CSV, JSON or XML.

E.g. The basic details - headers and version - and the sections, which is what you get if you don't ask for anything else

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
| `Basic`     | Type, machine, subsystem, compile time, characteristics, versions, whether it is .NET, the PDB, and the version details |
| `Sections`  | Each section: its name, addresses, sizes and characteristics (shown with `Basic` if you don't ask for anything) |
| `Imports`   | Each imported function and the DLL it comes from (including delay loaded imports, and imports by ordinal as `#<ordinal>`) |
| `Exports`   | Each exported function with its ordinal and address - and the function it is forwarded to, if it is a forwarder           |
| `Hashes`    | MD5, SHA-1 and SHA-256 of the file, the import hash (ImpHash) if it imports anything, and the type reference hash for a .NET assembly |
| `Resources` | The version information, and a list of the resources (type, name, language, size)                                         |
| `Signature` | The embedded Authenticode signature (subject, issuer, serial number, thumbprint, validity, signing time, and whether it matches the file), and whether the file is signed by a Windows catalog |
| `DotNet`    | For a managed assembly: its name, version, culture, public key token and strong name, target framework, runtime version and flags, module id, and a table of the assemblies it references (with their versions and public key tokens) |

Wildcards

- `*` matches any number of characters and `?` a single one, in the file name and in the folder names. Sub folders are
  only searched where `**` is used, which matches any depth of them (none included): `bin\**\*.dll` is every DLL under `bin`,
  and `src\*\bin\*.exe` the EXEs in each project's `bin`. Links to folders are not followed by `**`. The folder, if there is
  one, is shown as it was typed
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

XML

- A `files` element with a `file` element for each file (its `name` an attribute), holding a `table` element for each table
  (its `title` an attribute), with a `row` for each row and a `cell` for each column - the column heading in a `column`
  attribute, as a heading isn't always a valid element name. The layout is the same however many files there are
- The values are the text shown in the tables, and a character XML can't hold is left out

Signature

- Most of Windows (`notepad.exe`, for one) has no signature of its own: it is covered by a catalog (`.cat`) that holds the file's
  hash. `Catalog signed` looks the file up that way and gives the catalog's name. A file can have both
- `Signature matches file` is whether the hash in the signature is the file's own. It does not say the certificate is trusted: that
  needs the certificate chain, and perhaps a revocation check over the network, so it isn't done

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
    <files>    The executables or DLLs to show the details of - the file name can include the wildcards * and ? (and ** for sub folders to any depth, in the folder part), to show every file that
               matches

OPTIONS:
                                               DEFAULT
    -t, --InfoType                                        The kind of information to show - can be given more than once, and is shown in the order given (Default: Basic and Sections). Values: Basic,
                                                          Sections, Imports, Exports, Hashes, Resources, Signature, DotNet
    -o, --OutputType                           Display    How to show the information: as tables to read, or as CSV, JSON or XML to use in other tools. Values: Display, Csv, Json, Xml
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information
    -!, --version                                         Prints version information

EXAMPLES:
    ExeInfo app.exe
    ExeInfo app.exe -t Imports
    ExeInfo kernel32.dll -t Basic -t Exports -t Hashes
    ExeInfo bin\*.dll -t Imports -o Csv
    ExeInfo bin\**\*.dll -t Basic -o Xml

OPTIONS FILES:
    Defaults can be set in ExeInfo.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### The basic details of an executable or DLL

```text
> ExeInfo sample.dll
                                                 Basic
┌─────────────────────┬────────────────────────────────────────────────────────────────────────────────┐
│ Property            │ Value                                                                          │
├─────────────────────┼────────────────────────────────────────────────────────────────────────────────┤
│ File                │ sample.dll                                                                     │
│ Size                │ 3,072 bytes                                                                    │
│ Type                │ DLL                                                                            │
│ Format              │ PE32+ (64-bit)                                                                 │
│ Machine             │ Amd64                                                                          │
│ Subsystem           │ WindowsCui                                                                     │
│ Compiled            │ 2020-09-13 12:26:40 UTC                                                        │
│ Characteristics     │ ExecutableImage, LargeAddressAware, Dll                                        │
│ DLL characteristics │ HighEntropyVirtualAddressSpace, DynamicBase, NxCompatible, TerminalServerAware │
│ Entry point         │ 0x00001000                                                                     │
│ Image base          │ 0x180000000                                                                    │
│ Size of image       │ 16,384 bytes                                                                   │
│ Linker version      │ 14.0                                                                           │
│ OS version          │ 6.0                                                                            │
│ Subsystem version   │ 6.0                                                                            │
│ Checksum            │ 0x00000000                                                                     │
│ .NET                │ No                                                                             │
│ Reproducible build  │ No                                                                             │
│ File version        │ 1.2.3.4                                                                        │
│ Product version     │ 1.2.3.4                                                                        │
│ Product name        │ ExeInfo test fixtures                                                          │
│ Company             │ Example Co                                                                     │
│ Description         │ Sample DLL for the ExeInfo tests                                               │
│ Copyright           │ Copyright (c) Example Co                                                       │
│ Original file name  │ sample.dll                                                                     │
└─────────────────────┴────────────────────────────────────────────────────────────────────────────────┘

                                         Sections
┌────────┬─────────────────┬──────────────┬──────────┬───────────────────────────────────┐
│ Name   │ Virtual address │ Virtual size │ Raw size │ Characteristics                   │
├────────┼─────────────────┼──────────────┼──────────┼───────────────────────────────────┤
│ .text  │      0x00001000 │            6 │      512 │ ContainsCode, MemExecute, MemRead │
│ .rdata │      0x00002000 │          314 │      512 │ ContainsInitializedData, MemRead  │
│ .rsrc  │      0x00003000 │        1,147 │    1,536 │ ContainsInitializedData, MemRead  │
└────────┴─────────────────┴──────────────┴──────────┴───────────────────────────────────┘
```

### Several kinds of information, in the order given

```text
> ExeInfo sample.dll -t Basic -t Exports -t Hashes
                                                 Basic
┌─────────────────────┬────────────────────────────────────────────────────────────────────────────────┐
│ Property            │ Value                                                                          │
├─────────────────────┼────────────────────────────────────────────────────────────────────────────────┤
│ File                │ sample.dll                                                                     │
│ Size                │ 3,072 bytes                                                                    │
│ Type                │ DLL                                                                            │
│ Format              │ PE32+ (64-bit)                                                                 │
│ Machine             │ Amd64                                                                          │
│ Subsystem           │ WindowsCui                                                                     │
│ Compiled            │ 2020-09-13 12:26:40 UTC                                                        │
│ Characteristics     │ ExecutableImage, LargeAddressAware, Dll                                        │
│ DLL characteristics │ HighEntropyVirtualAddressSpace, DynamicBase, NxCompatible, TerminalServerAware │
│ Entry point         │ 0x00001000                                                                     │
│ Image base          │ 0x180000000                                                                    │
│ Size of image       │ 16,384 bytes                                                                   │
│ Linker version      │ 14.0                                                                           │
│ OS version          │ 6.0                                                                            │
│ Subsystem version   │ 6.0                                                                            │
│ Checksum            │ 0x00000000                                                                     │
│ .NET                │ No                                                                             │
│ Reproducible build  │ No                                                                             │
│ File version        │ 1.2.3.4                                                                        │
│ Product version     │ 1.2.3.4                                                                        │
│ Product name        │ ExeInfo test fixtures                                                          │
│ Company             │ Example Co                                                                     │
│ Description         │ Sample DLL for the ExeInfo tests                                               │
│ Copyright           │ Copyright (c) Example Co                                                       │
│ Original file name  │ sample.dll                                                                     │
└─────────────────────┴────────────────────────────────────────────────────────────────────────────────┘

                                         Sections
┌────────┬─────────────────┬──────────────┬──────────┬───────────────────────────────────┐
│ Name   │ Virtual address │ Virtual size │ Raw size │ Characteristics                   │
├────────┼─────────────────┼──────────────┼──────────┼───────────────────────────────────┤
│ .text  │      0x00001000 │            6 │      512 │ ContainsCode, MemExecute, MemRead │
│ .rdata │      0x00002000 │          314 │      512 │ ContainsInitializedData, MemRead  │
│ .rsrc  │      0x00003000 │        1,147 │    1,536 │ ContainsInitializedData, MemRead  │
└────────┴─────────────────┴──────────────┴──────────┴───────────────────────────────────┘

                       Exports
┌─────────┬───────┬────────────┬─────────────────────┐
│ Ordinal │ Name  │ Address    │ Forwarded to        │
├─────────┼───────┼────────────┼─────────────────────┤
│       1 │ Alpha │ 0x00001000 │                     │
│       2 │ Beta  │ 0x00001002 │                     │
│       3 │ Gamma │ 0x00002108 │ NTDLL.RtlGetVersion │
└─────────┴───────┴────────────┴─────────────────────┘

                                           Hashes
┌───────────────────────┬──────────────────────────────────────────────────────────────────┐
│ Algorithm             │ Value                                                            │
├───────────────────────┼──────────────────────────────────────────────────────────────────┤
│ MD5                   │ 4f7c6fff76c4946b759c5d30633ce362                                 │
│ SHA-1                 │ 553565bdfb567230c4e335f17617606d1b109917                         │
│ SHA-256               │ 167064bd5eb1aceb5fc1c13c87c0f90eca9a2851da1866756c06f428e8f620b4 │
│ Import hash (ImpHash) │ 0e8e6e166c4ad0f18fc6e798c90d3e7f                                 │
└───────────────────────┴──────────────────────────────────────────────────────────────────┘
```

### One file, as JSON (output not shown - it is long)

```text
> ExeInfo sample.dll -t Exports -o Json
```

### Every DLL in a folder, as CSV

```text
> ExeInfo bin\*.dll -t Imports -o Csv
```

## Notes

- `-t` can be given more than once, and the tables are shown in that order. `Basic` and `Sections` are the default
- The file name can include `*` and `?`, and `**` for sub folders (in the folder part). Each file is shown under its own name; one that is not a PE file is reported and skipped, and the exit code is 1
- CSV has a block (with its own header row) for each table. A value that starts `=`, `+`, `-` or `@` is prefixed with `'` so a spreadsheet does not treat it as a formula
- JSON is an array with an object for each file - always, so the layout doesn't depend on how many files there are - holding the `file` and its `tables`; each table has its `title`, its `columns` and its `rows`, each row an object keyed by the column headings. The values are the text shown in the tables, so numbers are strings
- XML is a `files` element with a `file` for each file, holding its `table`s, each with a `row` of `cell`s (the column heading is the `column` attribute)
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
