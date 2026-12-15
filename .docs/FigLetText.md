# FigLetText

## Overview

Renders text as large FIGlet-style ASCII art in the console, using built-in or external fonts.

## Version

[//]: # (APP_LATESTVERSION)

> FigLetText -!

```text
4.0.0.0-dev
```

## Usage

[//]: # (APP_HELPOUTPUT)

> FigLetText -?

```text
FigLetText v4.0.0.0-dev - Render text as large FIGlet-style ASCII art in the console
Copyright © 2004-2026 Martin Smith

DESCRIPTION:
Render text as large FIGlet-style ASCII art in the console

USAGE:
    FigLetText <text> [OPTIONS]

ARGUMENTS:
    <text>    The text to render

OPTIONS:
                         DEFAULT
    --fn, --FontName                Name of a built-in FIGlet font to use. Mutually exclusive with FontFile
    --ff, --FontFile                Path to an external FIGlet (.flf) font file to use. Mutually exclusive with FontName
    --ta, --Alignment    Left       The alignment of the rendered text within the console. Values: Left, Right, Centre (or Center)
    -h, -?, --help                  Prints help information
    -!, --version                   Prints version information

EXAMPLES:
    FigLetText "Hello World"
    FigLetText "Hello World" --fn Slant
    FigLetText "Hello World" --ta Centre
    FigLetText "Hello World" --ff C:\Fonts\custom.flf

NOTES:
    Built-In Fonts: OneRow, ThreeD, ThreeDDiagonal, ThreeByFive, FourMax, FiveLineOblique, Acrobatic, Alligator, Alligator2, Alligator3, Alpha, Alphabet, Amc3Line, Amc3Liv1, AmcAaa01, AmcNeko,
AmcRazor2, AmcRazor, AmcSlash, AmcSlder, AmcThin, AmcTubes, AmcUn1, Arrows, AsciiNewRoman, Avatar, B1FF, Banner, Banner3, Banner3D, Banner4, BarbWire, Basic, Bear, Bell, Benjamin, Big, BigChief,
BigFig, Binary, Block, Blocks, Bolger, Braced, Bright, Broadway, BroadwayKB, Bubble, Bulbhead, Caligraphy2, Caligraphy, Cards, CatWalk, Chiseled, Chunky, Coinstak, Cola, Colossal, Computer, Contessa,
Contrast, Cosmic, Cosmike, Crawford, Crazy, Cricket, Cursive, CyberLarge, CyberMedium, CyberSmall, Cygnet, DANC4, DancingFont, Decimal, DefLeppard, Diamond, DietCola, Digital, Doh, Doom, DosRebel,
DotMatrix, Double, DoubleShorts, DRPepper, DWhistled, EftiChess, EftiFont, EftiPiti, EftiRobot, EftiItalic, EftiWall, EftiWater, Epic, Fender, Filter, FireFontK, FireFontS, Flipped, FlowerPower,
FourTops, Fraktur, FunFace, FunFaces, Fuzzy, Georgia16, Georgia11, Ghost, Ghoulish, Glenyn, Goofy, Gothic, Graceful, Gradient, Graffiti, Greek, HeartLeft, HeartRight, Henry3d, Hex, Hieroglyphs,
Hollywood, HorizontalLeft, HorizontalRight, ICL1900, Impossible, Invita, Isometric1, Isometric2, Isometric3, Isometric4, Italic, Ivrit, Jacky, Jazmine, Jerusalem, Katakana, Kban, Keyboard, Knob,
Konto, KontoSlant, Larry3d, Lcd, Lean, Letters, LilDevil, LineBlocks, Linux, LockerGnome, Madrid, Marquee, MaxFour, Merlin1, Merlin2, Mike, Mini, Mirror, Mnemonic, Modular, Morse, Morse2, Moscow,
Mshebrew210, Muzzle, NancyJ, NancyJFancy, NancyJImproved, NancyJUnderlined, Nipples, NScript, NTGreek, NVScript, O8, Octal, Ogre, OldBanner, OS2, Pawp, Peaks, PeaksSlant, Pebbles, Pepper, Poison,
Puffy, Puzzle, Pyramid, Rammstein, Rectangles, RedPhoenix, Relief, Relief2, Rev, Reverse, Roman, Rot13, Rotated, Rounded, RowanCap, Rozzo, Runic, Runyc, SRelief, SantaClara, SBlood, Script, SerifCap,
Shadow, Shimrod, Short, Slant, Slide, ScriptSlant, Small, SmallCaps, IsometricSmall, KeyboardSmall, PoisonSmall, ScriptSmall, ShadowSmall, SlantSmall, TengwarSmall, Soft, Speed, Spliff, Stacey,
Stampate, Stampatello, Standard, Starstrips, Starwars, Stellar, Stforek, Stop, Straight, SubZero, Swampland, Swan, Sweet, Tanja, Tengwar, Term, Test1, Thick, Thin, ThreePoint, Ticks, TicksSlant,
Tiles, TinkerToy, Tombstone, Train, Trek, Tsalagi, Tubular, Twisted, TwoPoint, Univers, UsaFlag, Varsity, Wavy, Weird, WetLetter, Whimsy, Wow

OPTIONS FILES:
    Defaults can be set in FigLetText.options, read from the application folder,
    then your home folder, then the current folder. Later values override earlier ones,
    and the command line overrides all. Use @filename to read arguments from a file (@@ for a literal @).
```

## Examples

### Render text in the default font

```text
> FigLetText "Hello World"
```

### A built-in font

```text
> FigLetText "Hello World" --fn Slant
```

### Centred in the console

```text
> FigLetText "Hello World" --ta Centre
```

### A font from a file

```text
> FigLetText "Hello World" --ff C:\Fonts\custom.flf
```

## Notes

- `--FontName` and `--FontFile` are mutually exclusive. The built-in font names are listed in the usage above
- The alignment accepts `Center` as well as `Centre`
- The output is as wide as the font makes it, and alignment is relative to the console width, so output is not shown here
- Defaults can be set in an options file (see OPTIONS FILES in the usage above), and `-@` / `-$` skip them for a single run
