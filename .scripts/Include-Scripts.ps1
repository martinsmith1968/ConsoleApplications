#---------------------------------------------------------------------------------------------------
# Common helpers for the scripts in this folder
#---------------------------------------------------------------------------------------------------

#---------------------------------------------------------------------------------------------------
# Creates a Guid from some text, so the same text always gives the same Guid (The MD5 hash of the text is the 16 bytes a Guid needs)
function New-DeterministicGuid {
    param (
        [Parameter(Mandatory = $true)]
        [string]$text
    )

    $hash = [System.Security.Cryptography.MD5]::HashData([System.Text.Encoding]::UTF8.GetBytes($text))

    return [System.Guid]::new($hash)
}

#---------------------------------------------------------------------------------------------------
# Finds the project file of every executable app under the apps folder (Name -> project file)
function Get-AppProjects {
    param (
        [Parameter(Mandatory = $true)]
        [string]$apps_path,
        [string[]]$names = @()
    )

    $projects = [ordered]@{}

    foreach ($project in Get-ChildItem -Path $apps_path -Filter "*.csproj" -File -Recurse -Depth 1 | Sort-Object Name) {
        if ( -not (Select-String -Path $project.FullName -Pattern "<OutputType>(Win)?Exe</OutputType>" -Quiet) ) {
            continue
        }

        $name = $project.BaseName
        if ( $names.Count -gt 0 -and $names -notcontains $name ) {
            continue
        }

        $projects[$name] = $project
    }

    return $projects
}

#---------------------------------------------------------------------------------------------------
# Builds an app in Release configuration into the output folder, returning the path of its exe (or $null on failure)
function Build-App {
    param (
        [Parameter(Mandatory = $true)]
        [System.IO.FileInfo]$project,
        [Parameter(Mandatory = $true)]
        [string]$output_path
    )

    # AssemblyVersion is a wildcard (0.1.0.*) so changes on every build, and it appears in the help
    # header - pin it, so the generated docs are stable from one run to the next
    & dotnet build $project.FullName -c Release -o $output_path -p:AssemblyVersion=0.1.0.0 --nologo -v quiet | Out-Host
    if ( $LASTEXITCODE -ne 0 ) {
        return $null
    }

    $exe = Join-Path -Path $output_path -ChildPath ($project.BaseName + ".exe")
    if ( Test-Path -Path $exe -PathType Leaf ) {
        return $exe
    }

    return $null
}

#---------------------------------------------------------------------------------------------------
# An app writes its output using the console's output encoding - UTF-8 in a UTF-8 console, but an OEM
# code page when there is no console (e.g. run from a pipe). So decode as UTF-8 if the bytes are valid
# UTF-8, otherwise as the OEM code page.
function ConvertFrom-AppOutputBytes {
    param (
        [byte[]]$bytes
    )

    try {
        return [System.Text.UTF8Encoding]::new($false, $true).GetString($bytes)
    }
    catch [System.Text.DecoderFallbackException] {
        $oem = [System.Globalization.CultureInfo]::CurrentCulture.TextInfo.OEMCodePage
        return [System.Text.Encoding]::GetEncoding($oem).GetString($bytes)
    }
}

#---------------------------------------------------------------------------------------------------
# Runs an app and returns its exit code and (UTF-8 decoded) output. An app that doesn't finish
# within the timeout is killed.
function Invoke-App {
    param (
        [Parameter(Mandatory = $true)]
        [string]$app_full_path,
        [string[]]$arguments = @(),
        [int]$timeout_seconds = 30
    )

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $app_full_path
    # Explicitly pass PowerShell's logical location : Push-Location/Set-Location don't reliably keep
    # Environment.CurrentDirectory in sync with $PWD
    $psi.WorkingDirectory = (Get-Location).Path
    $arguments | ForEach-Object { $psi.ArgumentList.Add($_) }
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError  = $true
    $psi.UseShellExecute        = $false
    $psi.CreateNoWindow         = $true

    $proc = [System.Diagnostics.Process]::Start($psi)

    # Drain both streams concurrently, to avoid the classic deadlock where the child blocks writing
    # to a full pipe while we're blocked reading the other one
    $stdout_buffer = New-Object System.IO.MemoryStream
    $stderr_buffer = New-Object System.IO.MemoryStream
    $stdout_task = $proc.StandardOutput.BaseStream.CopyToAsync($stdout_buffer)
    $stderr_task = $proc.StandardError.BaseStream.CopyToAsync($stderr_buffer)

    $timed_out = -not $proc.WaitForExit($timeout_seconds * 1000)
    if ( $timed_out ) {
        $proc.Kill($true)
        $proc.WaitForExit()
    }

    [System.Threading.Tasks.Task]::WaitAll(@($stdout_task, $stderr_task))

    return @{
        StdOut   = ConvertFrom-AppOutputBytes -bytes $stdout_buffer.ToArray()
        StdErr   = ConvertFrom-AppOutputBytes -bytes $stderr_buffer.ToArray()
        ExitCode = $proc.ExitCode
        TimedOut = $timed_out
    }
}

#---------------------------------------------------------------------------------------------------
# Converts app output to lines for a doc : no trailing whitespace on any line (Spectre pads
# tables and grids to the full width), and no trailing blank lines
function ConvertTo-HelpLines {
    param (
        [string]$text
    )

    $lines = ($text.TrimEnd("`r", "`n") -split "`r?`n") | ForEach-Object { $_.TrimEnd() }

    return @($lines)
}
