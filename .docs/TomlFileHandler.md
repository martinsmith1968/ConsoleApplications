# TomlFileHandler

## Overview

Reads, writes, deletes, exports and checks for keys and sections in a TOML file.

E.g. Create the file if it isn't there, and delete without minding if the key was already gone

```cmd
TomlFileHandler set -f new.toml -s server -n port -v 8080 -c
TomlFileHandler delete -f settings.toml -s server -n port -m
```

E.g. Test in a script - the exit code is 0 if it's there and 1 if not, and nothing is printed

```cmd
TomlFileHandler SectionExists -f settings.toml -s server || echo No server section
TomlFileHandler ValueExists -f settings.toml -s server -n ports -i 2 && echo There is a third port
```

## Version

[//]: # (APP_LATESTVERSION)

> TomlFileHandler -!

```text
4.1.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> TomlFileHandler -?

```text
TomlFileHandler v4.1.0.0-dev -

USAGE:
    TomlFileHandler [OPTIONS] <COMMAND>

COMMANDS:
    get              Get a value from a TOML file
    set              Set a value in a TOML file (creating the file, if asked to)
    delete           Delete a Section or Value from a TOML file
    export           Export a TOML file in a different format
    ValueExists      Check whether a key (or an element of an array) exists in a TOML file (exit code 0 if it does, 1 if not - nothing is printed)
    SectionExists    Check whether a section exists in a TOML file (exit code 0 if it does, 1 if not - nothing is printed)

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    TomlFileHandler get -f settings.toml -s database -n server
    TomlFileHandler get -f settings.toml -s database -n ports -i 2
    TomlFileHandler set -f settings.toml -s database -n server -v localhost
    TomlFileHandler set -f new.toml -s database -n server -v localhost -c
    TomlFileHandler delete -f settings.toml -s database -n server
    TomlFileHandler delete -f settings.toml -s database
    TomlFileHandler export -f settings.toml
    TomlFileHandler export -f settings.toml -t INI -o settings.ini
    TomlFileHandler ValueExists -f settings.toml -s database -n server
    TomlFileHandler ValueExists -f settings.toml -s database -n ports -i 2
    TomlFileHandler SectionExists -f settings.toml -s database
```

### get

[//]: # (CMD_HELPOUTPUT get)

> TomlFileHandler get -?

```text
TomlFileHandler v4.1.0.0-dev -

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
TomlFileHandler v4.1.0.0-dev -

DESCRIPTION:
Set a value in a TOML file (creating the file, if asked to)

USAGE:
    TomlFileHandler set [OPTIONS]

OPTIONS:
    -f, --FileName                             The TOML file name to read. Required
    -s, --SectionName                          The TOML section to access
    -n, --KeyName                              The TOML Key name to access. Required
    -i, --ValueIndex                           The TOML Key value index to access (For Array values)
    -v, --Value                                The value to set. Required
    -c, --CreateFile +/-                       Create the file if it doesn't exist (the folder must)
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
TomlFileHandler v4.1.0.0-dev -

DESCRIPTION:
Delete a Section or Value from a TOML file

USAGE:
    TomlFileHandler delete [OPTIONS]

OPTIONS:
    -f, --FileName                             The TOML file name to read. Required
    -s, --SectionName                          The TOML section to access
    -n, --KeyName                              The TOML Key name to delete (Default: delete the whole section)
    -m, --IgnoreMissing +/-                    Don't fail if the key or section isn't there - so the command can be repeated safely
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
TomlFileHandler v4.1.0.0-dev -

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

- `get` of a missing key or section reports "Key not found" and exits 1. So does an element that isn't there (`-i`, which counts from the end if negative: `-i -1` is the last); an index on something that isn't an array is an error
- `-t` says what type to expect: String (the default), Int, Long, Bool, Float, DateTime or DateTimeOffset. `--fmt` formats the value before it is shown
- `delete` with `-n` deletes that key (from the section, or the top level if there is no `-s`); with just `-s` it deletes the whole section. One that is not there is reported and exits 1, and the file is left untouched - unless `-m|--IgnoreMissing` is given, when it exits 0 (the file is still left untouched), so the command can be repeated safely in a script
- `set -c|--CreateFile` creates the file if it doesn't exist (the folder must). `-i` must be 0 or greater for `set`
- `ValueExists` (`-n`, with `-i` for an array element) and `SectionExists` print nothing and exit 0 if it is there, and 1 if it isn't. A plain value isn't a section, and a key that isn't an array has no elements. A missing file is an error, not a "no"
- `export` writes JSON (the default) or INI to the console, or to `-o` a file (`--overwrite` to replace one that exists). JSON keeps the types, with dates as TOML text; INI has a `[section]` for each table (`[outer.inner]` when nested), an array as `key[0]=`, `key[1]=` ... and an array of tables as `[name[0]]`, `[name[1]]` ...
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
