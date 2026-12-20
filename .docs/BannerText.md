# BannerText

## Overview

Prints text banners in the console, with alignment and header/footer options.

## Version

[//]: # (APP_LATESTVERSION)

> BannerText -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> BannerText -?

```text
BannerText v4.0.0.0-dev - Print text banners in the console
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Prints text banners, with alignment and header/footer/affix options

USAGE:
    BannerText <text> [OPTIONS]

ARGUMENTS:
    <text>    The text line(s) to display

OPTIONS:
                                    DEFAULT
    --hlc, --HeaderLineChar         *          The character to use for header lines
    --hln, --HeaderLineCount        1          The number of header lines to print
    --flc, --FooterLineChar         *          The character to use for footer lines
    --fln, --FooterLineCount        1          The number of footer lines to print
    --tlc, --TextLineChar           *          The character to use for the text line prefix/suffix
    --tpc, --TitlePrefixCount       2          The number of prefix characters before each text line
    --tsc, --TitleSuffixCount       2          The number of suffix characters after each text line
    --tpgs, --TitlePrefixGapSize    2          The gap size between the prefix and the text
    --tsgs, --TitleSuffixGapSize    2          The gap size between the text and the suffix
    --ta, --Alignment               Left       How to align the text line(s). Values: Left, Right, Center
    --minl, --MinTotalLength        0          The minimum total line length
    --maxl, --MaxTotalLength        0          The maximum total line length
    -h, -?, --help                             Prints help information
    -!, --version                              Prints version information

EXAMPLES:
    BannerText "Hello World"
    BannerText "Hello World" --minl 80
    BannerText "Hello World" --minl 80 --ta Center
    BannerText "Hello World" --hlc # --flc # --tlc #

OPTIONS FILES:
    Defaults can be set in BannerText.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### A simple banner

```text
> BannerText "Hello World"
*******************
**  Hello World  **
*******************
```

### Padded to a minimum width and centred

```text
> BannerText "Hello World" --minl 40 --ta Center
****************************************
**            Hello World             **
****************************************
```

### Using a different character

```text
> BannerText "Hello World" --hlc # --flc # --tlc #
###################
##  Hello World  ##
###################
```

## Notes

- Header, footer and text line characters, and the number of header / footer lines, are all options (`--hlc`, `--flc`, `--tlc`, `--hln`, `--fln`)
- `--minl` and `--maxl` set the minimum and maximum total line length; the text is padded to the minimum and aligned with `--ta` (Left, Right or Center)
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
