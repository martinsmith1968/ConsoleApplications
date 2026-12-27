<#
.SYNOPSIS
    Builds each app, captures its help (and version) output, and binds it into the docs.

.DESCRIPTION
    For every app under apps\ :
      1. Builds it in Release configuration into a temporary folder
      2. Runs it with -? (and each command with -?, for multi-command apps) and -! (if supported)
         and writes the output to .docs\HelpText\<App>[-<Command>].About.txt / <App>.Version.txt
      3. Replaces the content that follows these slugs in .docs\<App>.md, with that output :
            [//]: # (APP_LATESTVERSION)
            [//]: # (APP_HELPOUTPUT)
            [//]: # (CMD_HELPOUTPUT <command>)

.PARAMETER Apps
    Only process the named apps (Default is all apps)

.PARAMETER SkipBuild
    Reuse the apps already built into the temp folder by an earlier run
#>
param (
    [string[]]$Apps = @(),
    [switch]$SkipBuild
)

. $PSScriptRoot\Include-Scripts.ps1

$ErrorActionPreference = "Stop"

#---------------------------------------------------------------------------------------------------

$latest_version_slug        = "[//]: # (APP_LATESTVERSION)"
$help_output_slug           = "[//]: # (APP_HELPOUTPUT)"
$command_output_slug_prefix = "[//]: # (CMD_HELPOUTPUT"
$command_output_slug_suffix = ")"

$repo_path            = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$apps_path            = Join-Path $repo_path "apps"
$docs_folder          = Join-Path $repo_path ".docs"
$docs_helptext_folder = Join-Path $docs_folder "HelpText"

# NOTE: This folder name is the same every time, so a run can reuse an earlier build (-SkipBuild)
$run_id         = (New-DeterministicGuid -text "ConsoleApplications.PopulateHelpText").ToString("N")
$temp_run_path  = Join-Path -Path ([System.IO.Path]::GetTempPath()) -ChildPath $run_id
$release_path   = Join-Path -Path $temp_run_path -ChildPath "Release"

Write-Host "Apps Path    : $($apps_path)"
Write-Host "Docs Path    : $($docs_folder)"
Write-Host "Release Path : $($release_path)"

New-Item -Path $docs_helptext_folder -ItemType Directory -Force | Out-Null
New-Item -Path $release_path -ItemType Directory -Force | Out-Null

# NOTE: When output is redirected (as it is here), the apps wrap their help at CommonCommandApp.RedirectedOutputWidth

#---------------------------------------------------------------------------------------------------
# Find (and build) the Apps

$projects = Get-AppProjects -apps_path $apps_path -names $Apps
if ( $projects.Count -eq 0 ) {
    Write-Host "No apps found in : $($apps_path)" -ForegroundColor Red
    exit 1
}
Write-Host "$($projects.Count) Apps found" -ForegroundColor Green

$run_apps = [ordered]@{}
foreach ( $project in $projects.GetEnumerator() ) {
    $app_name   = $project.Key
    $output_dir = Join-Path -Path $release_path -ChildPath $app_name

    if ( $SkipBuild ) {
        $exe = Join-Path -Path $output_dir -ChildPath "$($app_name).exe"
        if ( -not (Test-Path -Path $exe -PathType Leaf) ) {
            Write-Host "  $($app_name) - WARNING : not built, run without -SkipBuild" -ForegroundColor Yellow
            continue
        }
    }
    else {
        Write-Host "Building $($app_name)" -ForegroundColor Cyan
        if ( Test-Path -Path $output_dir ) { Remove-Item -Path $output_dir -Recurse -Force }
        $exe = Build-App -project $project.Value -output_path $output_dir
        if ( $null -eq $exe ) {
            Write-Host "  $($app_name) - WARNING : build failed, skipping" -ForegroundColor Yellow
            continue
        }
    }

    $run_apps[$app_name] = $exe
}

#---------------------------------------------------------------------------------------------------
# Generate the Version and About help text for each App

Write-Host "Generating $($run_apps.Count) applications Help Text"
$generated = @{}
Push-Location -Path $temp_run_path
try {
    foreach ( $app in $run_apps.GetEnumerator() ) {
        $app_name = $app.Key
        $app_exe  = $app.Value

        Write-Host "Processing App: $($app_name)" -ForegroundColor Cyan

        $about = Invoke-App -app_full_path $app_exe -arguments @("-?")
        if ( $about.TimedOut -or $about.StdOut -notmatch "USAGE:" ) {
            Write-Host "  $($app_name) - WARNING : -? did not produce help text (exit code $($about.ExitCode)), skipping" -ForegroundColor Yellow
            continue
        }

        $about_file = Join-Path -Path $docs_helptext_folder -ChildPath "$($app_name).About.txt"
        $about_text = ConvertTo-HelpLines -text $about.StdOut
        Write-Host "  Writing About info to: $($about_file)"
        Set-Content -Path $about_file -Value $about_text -Encoding UTF8

        # Version : only if the app supports it (-!)
        $version_file = Join-Path -Path $docs_helptext_folder -ChildPath "$($app_name).Version.txt"
        $version = Invoke-App -app_full_path $app_exe -arguments @("-!")
        if ( -not $version.TimedOut -and $version.ExitCode -eq 0 -and -not [string]::IsNullOrWhiteSpace($version.StdOut) ) {
            Write-Host "  Writing Version info to: $($version_file)"
            Set-Content -Path $version_file -Value (ConvertTo-HelpLines -text $version.StdOut) -Encoding UTF8
        }
        else {
            Write-Host "  -! not supported by $($app_name), no Version info" -ForegroundColor DarkGray
            Remove-Item -Path $version_file -Force -ErrorAction SilentlyContinue
        }

        # Multi-command apps : each command listed under COMMANDS: has its own help
        $commands = @()
        $in_commands_section = $false
        $command_indent = -1
        foreach ( $line in $about_text ) {
            if ( $line.Trim() -eq "COMMANDS:" ) {
                $in_commands_section = $true
                continue
            }
            if ( $in_commands_section ) {
                if ( $line.Trim() -eq "" ) { break }
                # The first line of the section sets the indent a command starts at (whatever
                # CommonHelpProvider.IndentSize is); lines indented deeper are wrapped descriptions
                # (the first name is the command, any aliases follow it: "month, mon")
                if ( $line -match '^(\s+)([^\s,]+)' ) {
                    if ( $command_indent -lt 0 ) { $command_indent = $Matches[1].Length }
                    if ( $Matches[1].Length -eq $command_indent ) { $commands += $Matches[2] }
                }
            }
        }

        # Clear out stale command help (e.g. for a command that has been removed)
        Get-ChildItem -Path $docs_helptext_folder -Filter "$($app_name)-*.About.txt" -File | Remove-Item -Force

        foreach ( $command in $commands ) {
            Write-Host "  Generating Help info for Command: $($command)"
            $command_help = Invoke-App -app_full_path $app_exe -arguments @($command, "-?")
            $command_file = Join-Path -Path $docs_helptext_folder -ChildPath "$($app_name)-$($command).About.txt"
            Set-Content -Path $command_file -Value (ConvertTo-HelpLines -text $command_help.StdOut) -Encoding UTF8
        }

        $generated[$app_name] = $true
    }
}
finally {
    Pop-Location
}

#---------------------------------------------------------------------------------------------------
# Bind the help text into the docs

Write-Host "Binding $($generated.Count) applications Docs"
foreach ( $app_name in $generated.Keys | Sort-Object ) {
    Write-Host "Processing App: $($app_name)" -ForegroundColor Cyan

    $doc_file = Join-Path -Path $docs_folder -ChildPath "$($app_name).md"
    if ( -not (Test-Path -Path $doc_file -PathType Leaf) ) {
        Write-Host "  WARNING: Doc file not found: $($doc_file)" -ForegroundColor Yellow
        continue
    }

    $doc_lines   = @(Get-Content -Path $doc_file)
    $new_content = @()

    for ( $i = 0; $i -lt $doc_lines.Count; $i++ ) {
        $line = $doc_lines[$i]

        $source_file = $null
        $prompt      = $null

        if ( $line -eq $latest_version_slug ) {
            $source_file = Join-Path -Path $docs_helptext_folder -ChildPath "$($app_name).Version.txt"
            $prompt      = "$($app_name) -!"
        }
        elseif ( $line -eq $help_output_slug ) {
            $source_file = Join-Path -Path $docs_helptext_folder -ChildPath "$($app_name).About.txt"
            $prompt      = "$($app_name) -?"
        }
        elseif ( $line.StartsWith($command_output_slug_prefix) -and $line.EndsWith($command_output_slug_suffix) ) {
            $command     = $line.Substring($command_output_slug_prefix.Length, $line.Length - $command_output_slug_prefix.Length - $command_output_slug_suffix.Length).Trim()
            $source_file = Join-Path -Path $docs_helptext_folder -ChildPath "$($app_name)-$($command).About.txt"
            $prompt      = "$($app_name) $($command) -?"
        }

        $new_content += $line

        if ( $null -eq $prompt ) {
            continue
        }

        if ( -not (Test-Path -Path $source_file -PathType Leaf) ) {
            Write-Host "  WARNING: Help file not found for slug $($line) : $($source_file)" -ForegroundColor Yellow
            continue
        }

        # If the slug is already followed by a generated block ("> prompt", then a fenced text block) skip over it, to replace it
        $j = $i + 1
        while ( $j -lt $doc_lines.Count -and $doc_lines[$j].Trim() -eq "" ) { $j++ }
        if ( $j -lt $doc_lines.Count -and $doc_lines[$j].StartsWith("> ") ) {
            $k = $j + 1
            while ( $k -lt $doc_lines.Count -and $doc_lines[$k].Trim() -eq "" ) { $k++ }
            if ( $k -lt $doc_lines.Count -and $doc_lines[$k] -eq '```text' ) {
                $close = $k + 1
                while ( $close -lt $doc_lines.Count -and $doc_lines[$close] -ne '```' ) { $close++ }
                $i = $close
            }
        }

        Write-Host "  Replacing slug in doc: $($line)"
        $new_content += ""
        $new_content += "> $($prompt)"
        $new_content += ""
        $new_content += '```text'
        $new_content += Get-Content -Path $source_file
        $new_content += '```'
    }

    Set-Content -Path $doc_file -Value $new_content -Encoding UTF8
}

Write-Host "DONE: Help Text Population Complete." -ForegroundColor Green
