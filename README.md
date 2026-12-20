# ConsoleApplications

Useful Console Applications in .NET

## Applications

- BackgroundTimer (Starts, pauses, resumes and stops named timers from separate commands, for timing the parts of a script)
- BannerText (Prints text banners, with alignment and header/rule options)
- Calendar (Renders a month or year calendar to the console, with an events table)
- DiskSummary (Summarises disk space used by the top level folders under a base folder, as a table, breakdown chart or bar chart)
- ExeInfo (Shows the details of Windows .exe or .dll files, with wildcards - headers, imports, exports, hashes and resources - as tables or CSV)
- FigLetText (Renders text as large FIGlet-style ASCII art, using built-in or external fonts)
- GUIDGenerator (Generates one or more GUID values)
- IniFileHandler (Reads or writes a key's value in an INI file)
- PauseN (Just because...)
- PrintFormat (Formats a .NET composite format string against supplied arguments)
- SpecialFolders (Lists Windows special folder names and their resolved paths)
- TextViewer (A full screen, scrollable text file viewer, with optional line numbers, tab width, Find, Go to Line, syntax highlighting, follow, piped-in text that is shown as it arrives, a choice of text encoding, and copy to the clipboard)
- Toaster (Windows toast-style popup notifications, stacked across instances, with dynamic text, gradient
  backgrounds and more - see [Toaster Todo](apps/Toaster/Todo-Toaster.md))
- TomlFileHandler (Reads or writes a key's value in a TOML file)
- VarList (Lists environment variables, with search/sort, output as a table or grid)

## Versioning

Every app has the same version. The major and minor numbers are set in one place - `VersionMajor` and
`VersionMinor` in [Directory.Build.props](Directory.Build.props) - which is also where the CI build
([ci-build.yml](.github/workflows/ci-build.yml)) reads them from. Local builds are `<major>.<minor>.0.0-dev`;
CI builds are `<major>.<minor>.<yyddd>.<run><attempt>` with a `-ci`, `-alpha` or `-beta` suffix where appropriate.

## Documentation

Help text for each app is in [.docs](.docs). It is generated from the apps' own `-?` / `-!` output by
`.scripts\PopulateHelpText.cmd` (builds every app, then rewrites the help blocks in the `.docs` files).

## Tests

Each app has a test project in [tests](tests). Most use [Snapshooter](https://github.com/SwissLife-OSS/snapshooter)
snapshots of the app's output (including its help and version text) in the project's `__snapshots__` folder. To change
a snapshot, delete its `.snap` file, run the tests, and review the difference.

## See Also

- [To Do](TODO.md)
