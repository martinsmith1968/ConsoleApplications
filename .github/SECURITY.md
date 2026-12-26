# Security Policy

## Supported versions

Only the [latest release](https://github.com/martinsmith1968/ConsoleApplications/releases/latest)
is supported. Fixes go onto `main` and ship in the next release; older releases are not patched.

## Reporting a vulnerability

Report privately through GitHub, **not** as a public issue:

[**Report a vulnerability**](https://github.com/martinsmith1968/ConsoleApplications/security/advisories/new)

Please include what the problem is, which app or library it affects, and how to reproduce it.

This is a hobby project maintained by one person, so there is no response-time guarantee.
Expect an acknowledgement within a couple of weeks.

## Scope

These are local console applications - they read and write files on the machine that runs them
and take no network input. The things worth reporting are therefore:

- An app writing outside the paths it was asked to, or following a path it should have rejected
- A vulnerable dependency that `dotnet restore`'s audit has not already flagged
- Anything in the build or release workflow that could let someone else's code into a release
