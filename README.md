# ConsoleApplications

Useful Console Applications in .NET

## Applications

- BackgroundTimer (Stub - not yet implemented)
- BannerText (Prints text banners, with alignment and header/rule options)
- Calendar (Renders a month or year calendar to the console, with an events table)
- DiskSummary (Summarises disk space used by the top level folders under a base folder, as a table, breakdown chart or bar chart)
- FigLetText (Renders text as large FIGlet-style ASCII art, using built-in or external fonts)
- GUIDGenerator (Generates one or more GUID values)
- IniFileHandler (Reads or writes a key's value in an INI file)
- PauseN (Just because...)
- PrintFormat (Formats a .NET composite format string against supplied arguments)
- SpecialFolders (Lists Windows special folder names and their resolved paths)
- Toaster (Windows toast-style popup notifications, stacked across instances, with dynamic text, gradient
  backgrounds and more - see [Toaster Todo](apps/Toaster/Todo-Toaster.md))
- TomlFileHandler (Reads or writes a key's value in a TOML file)
- VarList (Lists environment variables, with search/sort, output as a table or grid)

## Documentation

Help text for each app is in [.docs](.docs). It is generated from the apps' own `-?` / `-!` output by
`.scripts\PopulateHelpText.cmd` (builds every app, then rewrites the help blocks in the `.docs` files).

## See Also

- [To Do](TODO.md)
