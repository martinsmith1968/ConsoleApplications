# DotMake.CommandLine

## Evaluation status

Initial spike implementation using `DotMake.CommandLine` 3.8.0 and the repository's existing single-command conventions.

## Observed

- The project builds with no warnings or errors.
- `-?`, `-h` and `--help` show clean, structured help.
- `-v` and `--version` show `4.0.0.0-dev` plus source revision metadata.
- Positional `string[]` properties bind one or more values correctly.
- Short aliases and automatically generated kebab-case long names work.
- Booleans default to `False` or `True` and accept explicit values.
- Date values bind correctly and the source-generated handler runs as intended.
- The command class is concise and `Program.cs` has no parser boilerplate.

## To evaluate

- Negatable boolean syntax such as `-u-` / `--show-header+`
- Custom help formatting and themes
- Arguments files and response-file support
- Repeatable array options
- Subcommands and inherited options
- Parse-error formatting and exit-code behavior
- Custom exception handling
- AOT/trimming and source-generator diagnostics
