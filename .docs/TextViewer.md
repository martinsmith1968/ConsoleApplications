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
    TextViewer [filename] [OPTIONS]

ARGUMENTS:
    [filename]    The text file to view, or - to view text that is piped in (which is also what happens if there is no filename, and text is piped in)

OPTIONS:
                                               DEFAULT
    -n, --LineNumbers +/-                                 Show line numbers
    -t, --Tabs                                 4          The width of a tab stop, in characters
    -l, --Line                                 1          The line to start on (the first is 1) - or the last line, if the file is shorter
    -c, --Column                               1          The column to start at (the first is 1) - or the end of the line, if it is shorter
    -s, --Syntax                               Auto       Syntax highlighting: Auto (from the file's extension), None (switch it off) or the name of a language (e.g. C#, Json, XML)
    -e, --Encoding                             Auto       How the text is read: Auto (from the byte order mark - UTF-8 if there isn't one), or an encoding by name (utf-8, utf-16, windows-1252,
                                                          iso-8859-1, ascii ...) or code page number
    -f, --Follow +/-                                      Start at the end, and keep up with the file (or piped in text) as it grows (like tail -f) until you move away from the end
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

### View what is piped in

```text
> dir | TextViewer
> git diff | TextViewer --Syntax None
> TextViewer - < notes.txt
> ping -t localhost | TextViewer --Follow
```

### Follow a log file as it grows

```text
> TextViewer app.log --Follow
```

### Read a file in another encoding

```text
> TextViewer old.txt --Encoding windows-1252
> TextViewer export.csv -e utf-16
> type legacy.log | TextViewer -e 1252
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
| Ctrl+A                 | Select all                                          |
| Ctrl+C                 | Copy what is selected to the clipboard              |
| Ctrl+F                 | Find (opens the Find dialog)                        |
| Ctrl+G                 | Go to a line, or line:column                        |
| Shift+F                | Follow the file as it grows - and stop following    |
| F3 / Shift+F3          | Find next / previous (after the Find dialog is closed) |
| F10, or Alt+F / S / O  | The menu (File, Search, Options)                    |
| Ctrl+Q                 | Quit                                                |

In the Go to Line dialog, type a line (`40`) or a line and column (`40:7`), both counting from 1, and press Enter. A position past the end goes to the end, and anything that isn't a position is refused with a message.

In the Find dialog, Enter or **Next** finds the next match, **Previous** the one before, and Esc or **Close** closes it.
The search wraps around the file, and ignores case unless **Match case** is ticked. **Whole word** leaves out matches inside other words (`cat` in `concatenate`), and **Regex** takes the text as a regular expression (.NET syntax; a pattern that isn't one is refused with a message). Alt+M / Alt+W / Alt+R tick them without leaving the text box (or Tab to one and press Space). The options are remembered, and F3 / Shift+F3 use them.

The dialog says which match it found - `Match 3 of 17` - and so does the status bar (`[match 3 of 17]`) for as long as that match is the one selected. Counting stops at 10,000 (`3 of 10000+`), so a huge file full of matches doesn't hold the viewer up. Every match in view is highlighted, not just the current one.

## Notes

- The Options menu switches line numbers, word wrap and syntax highlighting on and off, and sets the tab width (2, 4 or 8)
- **Following** (`-f|--Follow`, or Shift+F, or Options > Follow) starts at the end of the file and adds whatever is written to it - the file is checked twice a second - keeping the end in view, as `tail -f` does. `[following]` shows in the status bar. Moving the cursor away from the end (scrolling back up to read something) stops following; Ctrl+End doesn't. A file that is truncated or replaced is read again from the start. If the file is deleted, what was read stays on screen and the status bar says `[file deleted]`; if it comes back (a log being rotated) it is read again from the start and followed. `-f` starts at the end whatever `-l` / `-c` say, and has no effect when the output is redirected
- **Piped text:** give no filename (with text piped in), or `-`, to view what is piped in. It is shown as it arrives, and the viewer stays where you are: `[receiving]` shows in the status bar until the input ends (`[end of input]`). `-f` (or Shift+F) keeps the end in view as more arrives, as it does for a file, so `ping -t localhost | TextViewer -f` is a live view. Quit with Ctrl+Q whenever you like. It is named `(stdin)`, so `Auto` syntax highlighting has no extension to go by - use `--Syntax` to name a language. Windows only: the viewer takes its keys from the console (`CONIN$`) rather than the pipe
- **Copying:** select with the mouse or Shift+arrows, or with Find (the match is selected) or Ctrl+A, and press Ctrl+C - or use the Edit menu (Copy, Select All). The text is copied as it is in the file - tabs and line endings included, not as it looks on the screen - and the status bar says how much (`Copied 6 characters`), or why not (`Nothing selected to copy`, `Couldn't copy to the clipboard` - the clipboard can be in use by another program)
- **Encoding** (`-e|--Encoding`): `Auto` (the default) goes by the file's byte order mark and reads it as UTF-8 if there isn't one, so a Windows-1252 (or other legacy) file shows wrong characters until it is told what it is. Give a name (`utf-8`, `utf-16`, `windows-1252`, `iso-8859-1`, `ascii`, ...) or a code page number (`1252`, `850`); anything .NET knows (plus the code pages) works, and anything else is refused. It applies to piped in text too, and to text added to a followed file. In the viewer, Options > Encoding... reads the file again as another encoding, keeping your line and column (a file only - piped in text has been turned into text already). The status bar says so when the encoding isn't UTF-8 (`Plain text, windows-1252`). An encoding that is asked for is used as it is - a byte order mark in the file is skipped only if it is that encoding's own
- `-l|--Line` and `-c|--Column` set where the cursor starts, counting from 1 (both default to 1). A line past the end of the file starts on the last line, and a column past the end of the line at the end of the line; the column counts characters, so a tab is one column. They have no effect when the output is redirected
- Syntax highlighting is on by default: `-s|--Syntax Auto` chooses the language from the file's extension (a file with no known language is shown plain), `None` switches it off, or give a language by name (`C#`, `Json`, `XML`, `HTML`, `CSS`, `JavaScript`, `Python`, `PowerShell`, `TSQL`, `VB`, `Java`, `Go`, `C++`, `MarkDown` and `XmlDoc` - case is ignored). The status bar shows the language in use, and the Options menu switches it on and off
- The viewer needs a real terminal. When its input or output is redirected (to a file or a pipe) it writes the file out instead, with tabs expanded and (with `-n`) numbered lines, so it can be used like `type`
- The whole file is read into memory, so it is meant for ordinary text files rather than very large logs
- A selection is taken into the Find dialog as it is: with **Regex** on it is escaped, so `a.b` is searched for as `a\.b`
- Built on the `Terminal.Gui.Editor` text control, which is still in alpha
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
