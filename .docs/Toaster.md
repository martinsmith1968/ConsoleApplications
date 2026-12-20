# Toaster

## Overview

Shows a custom Toast popup on the desktop, stacked across instances, with dynamic text and gradient backgrounds.

## Version

[//]: # (APP_LATESTVERSION)

> Toaster -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> Toaster -?

```text
Toaster v4.0.0.0-dev - Show a custom Toast popup on the desktop
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Show a custom Toast popup on the desktop, without using Windows native mechanism

USAGE:
    Toaster <text> [OPTIONS]

ARGUMENTS:
    <text>    The text to display

OPTIONS:
                                    DEFAULT
    --ti, --Title                                  Optional Title shown above the message
    -s, --TimeoutSeconds            5              Seconds before the toast disappears. 0 = stay until clicked
    --ta, --TextAlignment           Left           The alignment of the Text. Values: Left, Right, Centre (or Center)
    --tia, --TitleAlignment         Left           The alignment of the Title. Values: Left, Right, Centre (or Center)
    -l, --Location                  BottomRight    Location for where the Toast popup shows. Values: BottomRight, BottomLeft, TopRight, TopLeft, All
    -m, --Monitor                   Primary        Monitor for where the Toast popup shows. Values: Primary, All
    --bg, --BackgroundColour                       Background color for the toast popup
    --bgf, --BackgroundFillStyle    Solid          Background Fill style for the toast popup. Values: Solid, Vertical, Horizontal, DiagonalFromTopLeft, DiagonalFromTopRight
    --fg, --ForegroundColour        Auto           Foreground color for the Text
    --tt, --TransitionTime          1000           The transition time for the Window animation, in Milliseconds
    --hi, --HorizontalIndent        0              A Horizontal Indent to use when positioning the popup
    --ww, --WindowWidth             Auto           The width of the popup window, in pixels. Or Auto
    --snd, --Sound                                 Optional sound to play when the toast appears: a system sound name (Asterisk, Beep, Exclamation, Hand, Question) or a path to a .wav file
    --tfn, --TextFontName                          Font family name for the Text. Must be an installed font
    --tfs, --TextFontSize           13             Base font size for the Text, in points
    --tifn, --TitleFontName                        Font family name for the Title. Must be an installed font
    --tifs, --TitleFontSize         14             Base font size for the Title, in points
    --tfst, --TextFontStyle         Default        Font style for the Text: Default (this element's own default), Regular, Bold, Italic or BoldItalic. Values: Default, Regular, Bold, Italic,
                                                   BoldItalic
    --tifst, --TitleFontStyle       Default        Font style for the Title: Default (this element's own default), Regular, Bold, Italic or BoldItalic. Values: Default, Regular, Bold, Italic,
                                                   BoldItalic
    -h, -?, --help                                 Prints help information
    -!, --version                                  Prints version information

EXAMPLES:
    Toaster "Hello World"
    Toaster "The time is now: {now:h:mm tt}" --bg SkyBlue

OPTIONS FILES:
    Defaults can be set in Toaster.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### A simple toast

```text
> Toaster "Hello World"
```

### With a title, a colour and a longer timeout

```text
> Toaster "Build finished" --ti "CI" --bg SkyBlue -s 10
```

### With the current time in it

```text
> Toaster "The time is now: {now:h:mm tt}" --bg SkyBlue
```

## Notes

- A toast is a window, so there is no console output to show
- `-s 0` leaves the toast up until it is clicked
- Alignments accept `Center` as well as `Centre`. `--Sound` takes a system sound name or a path to a `.wav` file
- More detail on how it behaves is in `apps/Toaster/Todo-Toaster.md`
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
