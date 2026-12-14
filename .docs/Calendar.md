# Calendar

## Overview

Renders a month or year calendar to the console, with an events table.

## Version

[//]: # (APP_LATESTVERSION)

> Calendar -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> Calendar -?

```text
Calendar v4.0.0.0-dev - A simple app to draw a calendar in the console
Copyright © 2004-2026 Martin Smith

USAGE:
    Calendar [OPTIONS] <COMMAND>

COMMANDS:
    month, mon    Show a calendar for a single month
    year, yr      Show a grid of calendars covering a range of months in a year

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    Calendar month -m 7
    Calendar year -y 2000
    Calendar year -y 2000 -f 7
```

### month

[//]: # (CMD_HELPOUTPUT month)

> Calendar month -?

```text
Calendar v4.0.0.0-dev - A simple app to draw a calendar in the console
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Show a calendar for a single month

USAGE:
    Calendar month [OPTIONS]

OPTIONS:
    -y, --year                                 The Year to generate a Month calendar for
    -m, --month                                The Month to generate a Month calendar for
    --hide-header +/-                          Hide the header showing the Year and Month details
    -n, --no-highlight-today +/-               Don't show a highlight for today (if in the shown calendar)
    -e, --events-table +/-                     Show a table of events
    --ef, --events-file                        A CSV file of events to show (Date,Description,Category - Category is a Spectre.Console style, e.g. "yellow bold")
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in Calendar.month.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### year

[//]: # (CMD_HELPOUTPUT year)

> Calendar year -?

```text
Calendar v4.0.0.0-dev - A simple app to draw a calendar in the console
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Show a grid of calendars covering a range of months in a year

USAGE:
    Calendar year [OPTIONS]

OPTIONS:
                                               DEFAULT
    -y, --year                                            The Year to generate a Year calendar for
    -w, --width                                3          The maximum number of months to place side by side per row (fewer are shown if the terminal is too narrow)
    -f, --first-month                          1          The first month to show
    -t, --total-months                         12         The total number of months to show
    -n, --no-highlight-today +/-                          Don't show a highlight for today (if in the shown calendars)
    --ef, --events-file                                   A CSV file of events to show (Date,Description,Category - Category is a Spectre.Console style, e.g. "yellow bold")
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information

OPTIONS FILES:
    Defaults can be set in Calendar.year.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```
