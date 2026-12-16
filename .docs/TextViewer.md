# TextViewer

## Overview

A full screen, scrollable viewer for a text file, with optional line numbers, a choice of tab width and Find.

## Version

[//]: # (APP_LATESTVERSION)

> TextViewer -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> TextViewer -?

```text
TextViewer v4.0.0.0-dev - A full screen, scrollable text file viewer with optional line numbers, tab expansion and find
Copyright © 2004-2026 Martin Smith

USAGE:
    TextViewer <filename> [OPTIONS]

ARGUMENTS:
    <filename>    The text file to view

OPTIONS:
                                               DEFAULT
    -n, --LineNumbers +/-                                 Show line numbers
    -t, --Tabs                                 4          The width of a tab stop, in characters
    -l, --Line                                 1          The line to start on (the first is 1) - or the last line, if the file is shorter
    -c, --Column                               1          The column to start at (the first is 1) - or the end of the line, if it is shorter
    -s, --Syntax                               Auto       Syntax highlighting: Auto (from the file's extension), None (switch it off) or the name of a language (e.g. C#, Json, XML)
    -@, --ignore-default-arguments-file +/-               Control whether to read the Default arguments file (if present)
    -$, --ignore-local-arguments-file +/-                 Control whether to read the Local arguments file (if present)
    -h, -?, --help                                        Prints help information
    -!, --version                                         Prints version information

EXAMPLES:
    TextViewer readme.md
    TextViewer readme.md --LineNumbers
    TextViewer Program.cs -n --Tabs 2

OPTIONS FILES:
    Defaults can be set in TextViewer.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### View a file

```text
> TextViewer readme.md
```

### View a file with line numbers

```text
> TextViewer readme.md --LineNumbers
```

### View source code with a narrower tab width

```text
> TextViewer Program.cs -n --Tabs 2
```

### Start at a line and column

```text
> TextViewer Program.cs -l 120
> TextViewer Program.cs --Line 120 --Column 15
```

### Choose or switch off the syntax highlighting

```text
> TextViewer build.log --Syntax PowerShell
> TextViewer Program.cs --Syntax None
```

## Keys

| Key                    | Action                                              |
|------------------------|-----------------------------------------------------|
| Arrow keys             | Scroll a line (or column) at a time                 |
| PageUp / PageDown      | Scroll a page                                       |
| Home / End             | Start / end of the line                             |
| Ctrl+Home / Ctrl+End   | Start / end of the file                             |
| Ctrl+F                 | Find (opens the Find dialog)                        |
| F3 / Shift+F3          | Find next / previous (after the Find dialog is closed) |
| F10, or Alt+F / S / O  | The menu (File, Search, Options)                    |
| Ctrl+Q                 | Quit                                                |

In the Find dialog, Enter or **Next** finds the next match, **Previous** the one before, and Esc or **Close** closes it.
The search wraps around the file, and ignores case unless **Match case** is ticked.

## Notes

- The Options menu switches line numbers, word wrap and syntax highlighting on and off, and sets the tab width (2, 4 or 8)
- `-l|--Line` and `-c|--Column` set where the cursor starts, counting from 1 (both default to 1). A line past the end of the file starts on the last line, and a column past the end of the line at the end of the line; the column counts characters, so a tab is one column. They have no effect when the output is redirected
- Syntax highlighting is on by default: `-s|--Syntax Auto` chooses the language from the file's extension (a file with no known language is shown plain), `None` switches it off, or give a language by name (`C#`, `Json`, `XML`, `HTML`, `CSS`, `JavaScript`, `Python`, `PowerShell`, `TSQL`, `VB`, `Java`, `Go`, `C++`, `MarkDown` and `XmlDoc` - case is ignored). The status bar shows the language in use, and the Options menu switches it on and off
- The viewer needs a real terminal. When its input or output is redirected (to a file or a pipe) it writes the file out instead, with tabs expanded and (with `-n`) numbered lines, so it can be used like `type`
- The whole file is read into memory, so it is meant for ordinary text files rather than very large logs
- Built on the `Terminal.Gui.Editor` text control, which is still in alpha
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
