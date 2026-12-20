# BackgroundTimer

## Overview

Times things from outside them. Windows has no `time` command that can run any script or program and say how long it took,
so BackgroundTimer is an out-of-process alternative: start a named timer, do whatever you want, then stop the timer and it
tells you how long it was.

```cmd
BackgroundTimer start myprocess
myprocess
BackgroundTimer stop myprocess
```

```text
myprocess started at 18:27:10
...
... output from 'myprocess'
...
myprocess: stopped - 32 seconds
```

The name is just an identifier - use whatever makes sense in the output (names are not case sensitive). A script can have
as many timers going as it likes, and can check on one without interrupting it:

```cmd
BackgroundTimer start my-long-running-job
jobpart1
BackgroundTimer elapsed my-long-running-job -a "Part 1 complete"
jobpart2
BackgroundTimer elapsed my-long-running-job -a "Part 2 complete"
jobpart3
BackgroundTimer stop my-long-running-job
```

```text
my-long-running-job started at 18:14:13
...
my-long-running-job: Active - 28 seconds - Part 1 complete
...
my-long-running-job: Active - 50 seconds - Part 2 complete
...
my-long-running-job: stopped - 1 minutes, 4 seconds
```

A timer can also be paused and resumed (the time while it is paused isn't counted), cancelled (stopped without saying how long
it was), and listed. `purge` clears out the timers that scripts that failed part way left behind.

This is a .NET version of the C++ [Stopwatch](https://github.com/martinsmith1968/NativeWindowsConsoleApplicationsCPP/blob/master/.docs/Stopwatch.md).
It keeps the timers in a JSON file, rather than a delimited text one.

## Version

[//]: # (APP_LATESTVERSION)

> BackgroundTimer -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> BackgroundTimer -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

USAGE:
    BackgroundTimer [OPTIONS] <COMMAND>

COMMANDS:
    list              List all the Stopwatches
    start <name>      Start a named Stopwatch
    stop <name>       Stop a Stopwatch, showing how long it ran, and forget it
    cancel <name>     Cancel a Stopwatch - stop it without showing the elapsed time, and forget it
    elapsed <name>    Show how long a Stopwatch has run so far, without interrupting it
    pause <name>      Pause a running Stopwatch (its time so far is kept)
    resume <name>     Resume a paused Stopwatch
    purge             Purge old Stopwatches - those left behind by scripts that never stopped them

OPTIONS:
    -h, -?, --help    Prints help information
    -!, --version     Prints version information

EXAMPLES:
    BackgroundTimer list
    BackgroundTimer list -s Elapsed -r
    BackgroundTimer list -o Csv
    BackgroundTimer list -o Custom --fmt {name} started %H:%M
    BackgroundTimer start build
    BackgroundTimer start build -f -q
    BackgroundTimer stop build
    BackgroundTimer stop build -a Done
    BackgroundTimer cancel build
    BackgroundTimer elapsed build
    BackgroundTimer elapsed build -a Compiled
    BackgroundTimer pause build
    BackgroundTimer pause build -i
    BackgroundTimer resume build
    BackgroundTimer resume build -s
    BackgroundTimer purge -d 30
    BackgroundTimer purge -H 12 -s Inactive
```

### list

[//]: # (CMD_HELPOUTPUT list)

> BackgroundTimer list -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
List all the Stopwatches

USAGE:
    BackgroundTimer list [OPTIONS]

OPTIONS:
                                               DEFAULT
    --df, --DataFileName                                  The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)
    -v, --VerboseOutput +/-                               Show more of what is being done
    -o, --OutputType                           Display    How to show the list: for reading, as CSV or JSON for other tools, or with your own format. Values: Display, Csv, Json, Custom
    --fmt, --CustomFormat                                 The format for each Stopwatch, for -o Custom - with {name}, {state}, {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d
                                                          %H:%M:%S style codes
    -s, --SortBy                               Name       The field to put the Stopwatches in order by. Values: Name, Start, State, Elapsed
    -r, --SortReverse +/-                                 Put them in reverse order
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.list.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### start

[//]: # (CMD_HELPOUTPUT start)

> BackgroundTimer start -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Start a named Stopwatch

USAGE:
    BackgroundTimer start <name> [OPTIONS]

ARGUMENTS:
    <name>    The name of the Stopwatch - anything that makes sense in the output (not case sensitive)

OPTIONS:
    --df, --DataFileName                       The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)
    -v, --VerboseOutput +/-                    Show more of what is being done
    -f, --Force +/-                            Start it again, even if there is one with that name already (which is lost)
    -q, --Quiet +/-                            Don't say that it has started
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.start.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### stop

[//]: # (CMD_HELPOUTPUT stop)

> BackgroundTimer stop -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Stop a Stopwatch, showing how long it ran, and forget it

USAGE:
    BackgroundTimer stop <name> [OPTIONS]

ARGUMENTS:
    <name>    The name of the Stopwatch - anything that makes sense in the output (not case sensitive)

OPTIONS:
                                               DEFAULT
    --df, --DataFileName                                                                                                      The file to keep the timers in (Default: BackgroundTimer.json, in the
                                                                                                                              user's local application data)
    -v, --VerboseOutput +/-                                                                                                   Show more of what is being done
    -s, --ShowElapsedTime +/-                  True                                                                           Show the elapsed time
    -e, --ElapsedTimeFormat                    {name}: {action} - {days} days, {hours} hours, {minutes} minutes, {seconds}    The format to show the elapsed time in - with {name}, {action}, {state},
                                               seconds                                                                        {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d
                                                                                                                              %H:%M:%S style codes
    -a, --AdditionalText                                                                                                      Text to add to the end of the output
    -@, --ignore-default-arguments-file +/-                                                                                   Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                                                                                     Control whether to read the Local arguments file (if present)
    -h, -?, --help                                                                                                            Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.stop.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### cancel

[//]: # (CMD_HELPOUTPUT cancel)

> BackgroundTimer cancel -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Cancel a Stopwatch - stop it without showing the elapsed time, and forget it

USAGE:
    BackgroundTimer cancel <name> [OPTIONS]

ARGUMENTS:
    <name>    The name of the Stopwatch - anything that makes sense in the output (not case sensitive)

OPTIONS:
    --df, --DataFileName                       The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)
    -v, --VerboseOutput +/-                    Show more of what is being done
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.cancel.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### elapsed

[//]: # (CMD_HELPOUTPUT elapsed)

> BackgroundTimer elapsed -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Show how long a Stopwatch has run so far, without interrupting it

USAGE:
    BackgroundTimer elapsed <name> [OPTIONS]

ARGUMENTS:
    <name>    The name of the Stopwatch - anything that makes sense in the output (not case sensitive)

OPTIONS:
                                               DEFAULT
    --df, --DataFileName                                                                                                      The file to keep the timers in (Default: BackgroundTimer.json, in the
                                                                                                                              user's local application data)
    -v, --VerboseOutput +/-                                                                                                   Show more of what is being done
    -e, --ElapsedTimeFormat                    {name}: {state} - {days} days, {hours} hours, {minutes} minutes, {seconds}     The format to show the elapsed time in - with {name}, {action}, {state},
                                               seconds                                                                        {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d
                                                                                                                              %H:%M:%S style codes
    -a, --AdditionalText                                                                                                      Text to add to the end of the output
    -@, --ignore-default-arguments-file +/-                                                                                   Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                                                                                     Control whether to read the Local arguments file (if present)
    -h, -?, --help                                                                                                            Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.elapsed.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### pause

[//]: # (CMD_HELPOUTPUT pause)

> BackgroundTimer pause -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Pause a running Stopwatch (its time so far is kept)

USAGE:
    BackgroundTimer pause <name> [OPTIONS]

ARGUMENTS:
    <name>    The name of the Stopwatch - anything that makes sense in the output (not case sensitive)

OPTIONS:
                                               DEFAULT
    --df, --DataFileName                                                                                                      The file to keep the timers in (Default: BackgroundTimer.json, in the
                                                                                                                              user's local application data)
    -v, --VerboseOutput +/-                                                                                                   Show more of what is being done
    -s, --ShowElapsedTime +/-                  True                                                                           Show the elapsed time
    -e, --ElapsedTimeFormat                    {name}: {action} - {days} days, {hours} hours, {minutes} minutes, {seconds}    The format to show the elapsed time in - with {name}, {action}, {state},
                                               seconds                                                                        {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d
                                                                                                                              %H:%M:%S style codes
    -a, --AdditionalText                                                                                                      Text to add to the end of the output
    -i, --IgnoreInvalidState +/-                                                                                              Don't fail if the Stopwatch is in the wrong state for this - just carry on
    -@, --ignore-default-arguments-file +/-                                                                                   Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                                                                                     Control whether to read the Local arguments file (if present)
    -h, -?, --help                                                                                                            Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.pause.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### resume

[//]: # (CMD_HELPOUTPUT resume)

> BackgroundTimer resume -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Resume a paused Stopwatch

USAGE:
    BackgroundTimer resume <name> [OPTIONS]

ARGUMENTS:
    <name>    The name of the Stopwatch - anything that makes sense in the output (not case sensitive)

OPTIONS:
                                               DEFAULT
    --df, --DataFileName                                                                                                      The file to keep the timers in (Default: BackgroundTimer.json, in the
                                                                                                                              user's local application data)
    -v, --VerboseOutput +/-                                                                                                   Show more of what is being done
    -s, --ShowElapsedTime +/-                                                                                                 Show the elapsed time
    -e, --ElapsedTimeFormat                    {name}: {state} - {days} days, {hours} hours, {minutes} minutes, {seconds}     The format to show the elapsed time in - with {name}, {action}, {state},
                                               seconds                                                                        {days}, {hours}, {minutes}, {seconds} and the start time as %Y-%m-%d
                                                                                                                              %H:%M:%S style codes
    -a, --AdditionalText                                                                                                      Text to add to the end of the output
    -i, --IgnoreInvalidState +/-                                                                                              Don't fail if the Stopwatch is in the wrong state for this - just carry on
    -@, --ignore-default-arguments-file +/-                                                                                   Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                                                                                     Control whether to read the Local arguments file (if present)
    -h, -?, --help                                                                                                            Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.resume.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

### purge

[//]: # (CMD_HELPOUTPUT purge)

> BackgroundTimer purge -?

```text
BackgroundTimer v4.0.0.0-dev - Starts, pauses, resumes and stops named timers from separate commands - for timing the parts of a script
Copyright ? 2018-2026 Martin Smith

DESCRIPTION:
Purge old Stopwatches - those left behind by scripts that never stopped them

USAGE:
    BackgroundTimer purge [OPTIONS]

OPTIONS:
    --df, --DataFileName                       The file to keep the timers in (Default: BackgroundTimer.json, in the user's local application data)
    -v, --VerboseOutput +/-                    Show more of what is being done
    -d, --Days                                 Remove Stopwatches started before this many days ago (counting from the start of today)
    -H, --Hours                                Remove Stopwatches started before this many hours ago
    -s, --State                                Only remove Stopwatches in this state. Values: Active, Inactive
    -@, --ignore-default-arguments-file +/-    Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-      Control whether to read the Local arguments file (if present)
    -h, -?, --help                             Prints help information

OPTIONS FILES:
    Defaults can be set in BackgroundTimer.purge.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Time part of a script, and show it

```text
> BackgroundTimer start build
build started at 09:30:00
> BackgroundTimer stop build
build: stopped - 2 minutes, 40 seconds
```

### Pause, and carry on

```text
> BackgroundTimer pause build
build: paused - 1 minutes, 5 seconds
> BackgroundTimer resume build -s
build resumed
build: Active - 1 minutes, 5 seconds
```

### See everything that is going

```text
> BackgroundTimer list
build  : Active   - 3 minutes, 40 seconds
deploy : Inactive - 10 seconds

Found: 2 stopwatches
```

### The list for another tool

```text
> BackgroundTimer list -o Csv
Name,Started,State,ElapsedSeconds
build,2026-03-14T09:30:00+00:00,Active,220
deploy,2026-03-14T09:31:00+00:00,Inactive,10
```

### Clear out what was left behind

```text
> BackgroundTimer purge -d 30
Deleting: oldjob 2026-02-02 09:30:00 - Inactive

Stopwatches deleted: 1
```

## Notes

- The timers are kept in a JSON file: `BackgroundTimer.json` in the user's local application data (`%LOCALAPPDATA%\MartinSmith1968\BackgroundTimer`), or the one given with `--df|--DataFileName` - handy for keeping one script's timers apart from another's, or in a file a build agent can find. The file and its folder are made when the first timer is started
- Each timer has a `name`, when it was `started`, its `state` (`Active` while it is counting, `Inactive` while paused), the `accumulatedSeconds` from earlier runs, and `resumedAt`, when the current run began
- Every command that changes the file holds an exclusive lock on it from reading to writing (waiting up to 5 seconds), so scripts that run commands at the same time don't lose each other's changes
- `start` of a name that is already there fails (the one that is there carries on) unless `-f|--Force` is given, which starts it again. `-q|--Quiet` says nothing
- `stop`, `cancel`, `elapsed`, `pause` and `resume` of a name that isn't there fail with exit code 1. `pause` of one that is already paused, and `resume` of one that is running, fail too unless `-i|--IgnoreInvalidState` is given
- `stop` and `pause` show the elapsed time (`-s-` doesn't); `resume` doesn't (`-s` does). `-e|--ElapsedTimeFormat` changes how, and `-a|--AdditionalText` adds to the end of the line
- The format can use `{name}`, `{action}` (stopped, paused or resumed), `{state}`, `{days}`, `{hours}`, `{minutes}` and `{seconds}`, and the time the timer was started as the usual `%Y-%m-%d %H:%M:%S` style codes (`%Y %y %m %d %H %I %M %S %p %b %B %a %A %j %F %T`). The units at the start that are nothing are left off the default wording: "0 days, 0 hours, 5 minutes, 3 seconds" is shown as "5 minutes, 3 seconds"
- `list` is in name order, or by `-s|--SortBy` Start, State or Elapsed (`-r` reverses it), and shows the elapsed time to the second. `-o Csv` and `-o Json` give the start as ISO 8601 and the elapsed time as `ElapsedSeconds`, for other tools, with no "Found" line. `-o Custom --fmt` uses a format of your own for each line
- `purge` removes the timers started before `-d|--Days` days ago (counting from the start of today) or `-H|--Hours` hours ago, optionally only those in the state `-s|--State` gives. One of the two is needed. `-v` lists what it left alone too
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
