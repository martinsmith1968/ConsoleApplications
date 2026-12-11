@ECHO OFF

SETLOCAL

pwsh -NoProfile -File "%~dpn0.ps1" %*
