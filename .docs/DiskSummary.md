# DiskSummary

## Overview

Summarises the disk space occupied by the top level folders under a base folder, as a table, breakdown chart or bar chart.

## Version

[//]: # (APP_LATESTVERSION)

> DiskSummary -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> DiskSummary -?

```text
DiskSummary v4.0.0.0-dev - Summarises the disk space occupied by the top level folders under a base folder
Copyright © 2004-2026 Martin Smith

USAGE:
    DiskSummary [OPTIONS] <COMMAND>

COMMANDS:
    space <folder>    Show the disk space occupied by each top level folder under a base folder

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    DiskSummary space C:\Dev -o TotalSize -d
```

### space

[//]: # (CMD_HELPOUTPUT space)

> DiskSummary space -?

```text
DiskSummary v4.0.0.0-dev - Summarises the disk space occupied by the top level folders under a base folder
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Show the disk space occupied by each top level folder under a base folder

USAGE:
    DiskSummary space <folder> [OPTIONS]

ARGUMENTS:
    <folder>    The base folder to scan

OPTIONS:
                                               DEFAULT
    -s, --Style                                Table      The output style. Values: Table, Breakdown, Barchart
    -t, --OutputType                           Display    How to show the results: the table or chart given by the style, or as CSV, JSON or XML to use in other tools (sizes in bytes, no totals row, and
                                                          the style is ignored). Values: Display, Csv, Json, Xml
    -o, --OrderBy                              Name       The property to order the results by. Values: Name, TotalSize, SizeOnDisk
    -d, --OrderByDescending +/-                           Order the results descending
    --size-on-disk +/-                                    Also show the size on disk: each file's length rounded up to whole clusters, as Explorer's Size on disk does. The charts show it instead of
                                                          the file length
    -n, --HighlightCount                       3          How many of the largest folders to highlight in red in the Table style. 0 for none
    --totals-row +/-                           True       Show a totals row
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information

OPTIONS FILES:
    Defaults can be set in DiskSummary.space.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Space used by each sub folder, as a breakdown

```text
> DiskSummary space demo -s Breakdown
████████████████████████████████████████████████████████████████████████████████████████████████████████████████████████
■ docs 4.88 KB                                             ■ src 224.61 KB
Total: 229.49 KB
```

### As a bar chart

```text
> DiskSummary space demo -s Barchart
docs  4.88 KB
 src  ████████████████████████████████████████████████████████████████████████████████████████████████████████ 224.61 KB
Total: 229.49 KB
```

### As a table, largest first, without the totals row (output not shown - it includes creation and modification times)

```text
> DiskSummary space C:\Projects -o TotalSize -d --totals-row-
```

### As CSV, to use in other tools (output not shown - it includes creation and modification times)

```text
> DiskSummary space C:\Projects -t Csv -o TotalSize -d > projects.csv
```

### As JSON or XML (output not shown - it includes creation and modification times)

```text
> DiskSummary space C:\Projects -t Json
> DiskSummary space C:\Projects -t Xml
```

### Also showing the size on disk, highlighting only the largest folder (output not shown - it depends on the drive)

```text
> DiskSummary space C:\Projects --size-on-disk -o SizeOnDisk -d -n 1
```

## Notes

- Sizes are file lengths (`Total Space`) unless `--size-on-disk` is given, which adds a `Size on Disk` column to the table and makes the charts show it instead. That is each file rounded up to whole clusters of the drive being scanned (as Explorer shows it); it is an estimate - it does not allow for compression, sparse files or very small files NTFS keeps in the file table
- `-o SizeOnDisk` orders by the size on disk
- In the `Table` style the three largest folders are highlighted in red; `-n` changes how many (0 for none)
- `-t Csv`, `Json` or `Xml` write the folders as data rather than a table: sizes as plain byte counts (`totalBytes`, and `sizeOnDiskBytes` with `--size-on-disk`) and dates as ISO 8601 (CSV: `yyyy-MM-dd HH:mm:ss`). The style and the totals row are ignored. CSV has a header row, JSON is an array of objects (a missing date is `null`), XML a `folders` element of `folder` elements (a missing date is left out). A folder name that looks like a spreadsheet formula is written as text in CSV
- Inaccessible folders and reparse points (links / junctions) are skipped, and the number skipped is reported
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
