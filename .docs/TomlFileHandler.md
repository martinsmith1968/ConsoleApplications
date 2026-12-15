# TomlFileHandler

## Overview

Reads or writes a key's value in a TOML file.

## Version

[//]: # (APP_LATESTVERSION)

> TomlFileHandler -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> TomlFileHandler -?

```text
TomlFileHandler v4.0.0.0-dev - 

USAGE:
    TomlFileHandler [OPTIONS] <COMMAND>

COMMANDS:
    get       Get a value from a TOML file
    set       Set a value in a TOML file
    delete    Delete a Section or Value from a TOML file
    export    Export a TOML file in a different format

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    TomlFileHandler delete -f settings.toml -s database -n server
    TomlFileHandler delete -f settings.toml -s database
    TomlFileHandler export -f settings.toml
    TomlFileHandler export -f settings.toml -t INI -o settings.ini
```

### get

[//]: # (CMD_HELPOUTPUT get)

> TomlFileHandler get -?

```text
TomlFileHandler v4.0.0.0-dev -

DESCRIPTION:
Get a value from a TOML file

USAGE:
    TomlFileHandler get [OPTIONS]

OPTIONS:
                                               DEFAULT
    -f, --FileName                                        The TOML file name to read. Required
    -s, --SectionName                                     The TOML section to access
    -n, --KeyName                                         The TOML Key name to access. Required
    -i, --ValueIndex                                      The TOML Key value index to access (For Array values)
    -t, --type                                 String     The specific Data Type to expect (Default: String). Values: String, Int, Long, Bool, Float, DateTime, DateTimeOffset
    --fmt, --Format                                       How to format the value before output
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information

OPTIONS FILES:
    Defaults can be set in TomlFileHandler.get.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### set

[//]: # (CMD_HELPOUTPUT set)

> TomlFileHandler set -?

```text
TomlFileHandler v4.0.0.0-dev -

DESCRIPTION:
Set a value in a TOML file

USAGE:
    TomlFileHandler set [OPTIONS]

OPTIONS:
    -f, --FileName                             The TOML file name to read. Required
    -s, --SectionName                          The TOML section to access
    -n, --KeyName                              The TOML Key name to access. Required
    -i, --ValueIndex                           The TOML Key value index to access (For Array values)
    -v, --Value                                The value to set. Required
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in TomlFileHandler.set.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### delete

[//]: # (CMD_HELPOUTPUT delete)

> TomlFileHandler delete -?

```text
TomlFileHandler v4.0.0.0-dev - 

DESCRIPTION:
Delete a Section or Value from a TOML file

USAGE:
    TomlFileHandler delete [OPTIONS]

OPTIONS:
    -f, --FileName                             The TOML file name to read. Required
    -s, --SectionName                          The TOML section to access
    -n, --KeyName                              The TOML Key name to delete (Default: delete the whole section)
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in TomlFileHandler.delete.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### export

[//]: # (CMD_HELPOUTPUT export)

> TomlFileHandler export -?

```text
TomlFileHandler v4.0.0.0-dev - 

DESCRIPTION:
Export a TOML file in a different format

USAGE:
    TomlFileHandler export [OPTIONS]

OPTIONS:
                                               DEFAULT
    -f, --FileName                                        The TOML file name to read. Required
    -t, --FormatType                           JSON       The format to export to. Values: JSON, INI
    -o, --OutputFileName                                  The file to write the export to (Default: write it to the console)
    --overwrite +/-                                       Replace the output file if it already exists
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information

OPTIONS FILES:
    Defaults can be set in TomlFileHandler.export.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Read a value, as a number

```text
> TomlFileHandler get -f settings.toml -s server -n port -t Int
8080
```

### Change it, and read it back

```text
> TomlFileHandler set -f settings.toml -s server -n port -v 9090
> TomlFileHandler get -f settings.toml -s server -n port
9090
```

### Read one element of an array (for a file with `ports = [1, 2, 3]` under `[server]`; the index starts at 0)

```text
> TomlFileHandler get -f settings.toml -s server -n ports -i 1
```

### Delete a key, or a whole section

```text
> TomlFileHandler delete -f settings.toml -s server -n port
> TomlFileHandler delete -f settings.toml -s server
```

### Export as JSON (the default), or as INI to a file

```text
> TomlFileHandler export -f settings.toml
{
  "server": {
    "port": 8080
  }
}
> TomlFileHandler export -f settings.toml -t INI -o settings.ini
```

## Notes

- `get` of a missing key or section reports "Key not found" and exits 1
- `-t` says what type to expect: String (the default), Int, Long, Bool, Float, DateTime or DateTimeOffset. `--fmt` formats the value before it is shown
- `delete` with `-n` deletes that key (from the section, or the top level if there is no `-s`); with just `-s` it deletes the whole section. One that is not there is reported and exits 1, and the file is left untouched
- `export` writes JSON (the default) or INI to the console, or to `-o` a file (`--overwrite` to replace one that exists). JSON keeps the types, with dates as TOML text; INI has a `[section]` for each table (`[outer.inner]` when nested), an array as `key[0]=`, `key[1]=` ... and an array of tables as `[name[0]]`, `[name[1]]` ...
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
