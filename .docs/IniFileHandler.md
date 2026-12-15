# IniFileHandler

## Overview

Reads, writes, deletes and exports the keys and sections of an INI file.

E.g. Read a value

```cmd
IniFileHandler read -f settings.ini -s Database -k Server
```

E.g. Write a value (the key, and the section, are added if they don't exist)

```cmd
IniFileHandler write -f settings.ini -s Database -k Server -v localhost
```

E.g. Delete a key, or remove a whole section

```cmd
IniFileHandler delete -f settings.ini -s Database -k Server
IniFileHandler remove -f settings.ini -s Database
```

E.g. Export the whole file as CSV (Section, Key, Value), to the console or to a file

```cmd
IniFileHandler export -f settings.ini
IniFileHandler export -f settings.ini -t Csv -o settings.csv
```

Leave out the section name to access keys before the first section header (the "global" section) - except for
`remove`, which always needs a section name.

Notes

- `read`, `delete` and `remove` exit with a non-zero code (and write an error) if the file, section or key doesn't exist
- `write`, `delete` and `remove` hold an exclusive lock on the file while they read, change and rewrite it, so several
  running at the same time don't lose each other's changes. If another process keeps the file locked for more than
  5 seconds they fail with an error
- The file's encoding, line endings and `key=value` / `key = value` style are preserved, as are comments
- `export` lists the global keys first (with an empty Section), then each section's keys, in file order. A section with
  no keys has no rows. Fields are quoted where they contain a comma, quote or line break, as per RFC 4180. CSV is the
  only format supported so far. A value that starts with `=`, `+`, `-`, `@`, a tab or a carriage return is written with a `'` in front of it
  (and quoted), so a spreadsheet shows it as text instead of running it as a formula. It won't replace an existing output file unless
  `--overwrite` is given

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
IniFileHandler v4.0.0.0-dev - Reads or writes a key's value in a section of an INI file
Copyright © 2004-2026 Martin Smith

USAGE:
    IniFileHandler [OPTIONS] <COMMAND>

COMMANDS:
    read      Read a key's value from a section of an INI file
    write     Write a key's value to a section of an INI file (adding the key or section if needed)
    delete    Delete a key from a section of an INI file
    remove    Remove a whole section, and all its keys, from an INI file
    export    Export the whole contents of an INI file to another format (Section, Key, Value)

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    IniFileHandler read -f settings.ini -s Database -k Server
    IniFileHandler write -f settings.ini -s Database -k Server -v localhost
    IniFileHandler delete -f settings.ini -s Database -k Server
    IniFileHandler remove -f settings.ini -s Database
    IniFileHandler export -f settings.ini
    IniFileHandler export -f settings.ini -t Csv -o settings.csv
```

### read

[//]: # (CMD_HELPOUTPUT read)

> IniFileHandler read -?

```text
IniFileHandler v4.0.0.0-dev - Reads or writes a key's value in a section of an INI file
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Read a key's value from a section of an INI file

USAGE:
    IniFileHandler read [OPTIONS]

OPTIONS:
    -f, --FileName                             The INI file name to access. Required
    -s, --SectionName                          The Section name to access (Default: the global section, i.e. keys before any section)
    -k, --KeyName                              The Key name to access. Required
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in IniFileHandler.read.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### write

[//]: # (CMD_HELPOUTPUT write)

> IniFileHandler write -?

```text
IniFileHandler v4.0.0.0-dev - Reads or writes a key's value in a section of an INI file
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Write a key's value to a section of an INI file (adding the key or section if needed)

USAGE:
    IniFileHandler write [OPTIONS]

OPTIONS:
    -f, --FileName                             The INI file name to access. Required
    -s, --SectionName                          The Section name to access (Default: the global section, i.e. keys before any section)
    -k, --KeyName                              The Key name to access. Required
    -v, --Value                                The Value to write. Required
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in IniFileHandler.write.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### delete

[//]: # (CMD_HELPOUTPUT delete)

> IniFileHandler delete -?

```text
IniFileHandler v4.0.0.0-dev - Reads or writes a key's value in a section of an INI file
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Delete a key from a section of an INI file

USAGE:
    IniFileHandler delete [OPTIONS]

OPTIONS:
    -f, --FileName                             The INI file name to access. Required
    -s, --SectionName                          The Section name to access (Default: the global section, i.e. keys before any section)
    -k, --KeyName                              The Key name to access. Required
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in IniFileHandler.delete.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### remove

[//]: # (CMD_HELPOUTPUT remove)

> IniFileHandler remove -?

```text
IniFileHandler v4.0.0.0-dev - Reads or writes a key's value in a section of an INI file
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Remove a whole section, and all its keys, from an INI file

USAGE:
    IniFileHandler remove [OPTIONS]

OPTIONS:
    -f, --FileName                             The INI file name to access. Required
    -s, --SectionName                          The Section name to remove. Required
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in IniFileHandler.remove.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### export

[//]: # (CMD_HELPOUTPUT export)

> IniFileHandler export -?

```text
IniFileHandler v4.0.0.0-dev - Reads or writes a key's value in a section of an INI file
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Export the whole contents of an INI file to another format (Section, Key, Value)

USAGE:
    IniFileHandler export [OPTIONS]

OPTIONS:
                                               DEFAULT
    -f, --FileName                                        The INI file name to access. Required
    -t, --FormatType                           Csv        The format to export to. Values: Csv
    -o, --OutputFileName                                  The file to write the export to (Default: write it to the console)
    --overwrite +/-                                       Replace the output file if it already exists
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information

OPTIONS FILES:
    Defaults can be set in IniFileHandler.export.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Read a value

```text
> IniFileHandler read -f settings.ini -s server -k port
8080
```

### Change it, and read it back

```text
> IniFileHandler write -f settings.ini -s server -k port -v 9090
> IniFileHandler read -f settings.ini -s server -k port
9090
```

### Export everything as CSV

```text
> IniFileHandler export -f settings.ini
Section,Key,Value
server,host,localhost
server,port,9090
```

### Delete a key, and remove a whole section

```text
> IniFileHandler delete -f settings.ini -s server -k host
> IniFileHandler remove -f settings.ini -s server
```

## Notes

- Leave out `-s` to work on the global section (keys before any `[section]`)
- `write` preserves the file's encoding, line endings, comments and `key=value` style, and holds an exclusive lock (waiting up to 5 seconds) while it reads, changes and writes, so concurrent writes do not lose each other's changes
- `write` cannot create a new file - it must already exist. `read`, `delete` and `remove` report a missing file, key or section; `read` of a missing key exits 1
- `export -o <file>` writes to a file instead of the console (`--overwrite` replaces one that exists). CSV is the only format so far
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
