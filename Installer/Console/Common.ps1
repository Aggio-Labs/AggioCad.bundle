# Common.ps1 - the functions shared by the scripts of the test bench (Run.ps1, Commands.ps1)
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
# Dot-sourced by Run.ps1 and Commands.ps1, never run alone.

function Find-CoreConsole {
    <#
    .SYNOPSIS
    The path of accoreconsole.exe.

    .PARAMETER Version
    A year (2027), the full path of accoreconsole.exe, or empty for the most recent
    AutoCAD 2025 or later.
    #>
    param([string]$Version)

    if ($Version -and (Test-Path -LiteralPath $Version -PathType Leaf)) {
        return (Resolve-Path -LiteralPath $Version).Path
    }
    $roots = @($env:ProgramFiles, ${env:ProgramW6432}) | Where-Object { $_ } | Select-Object -Unique
    $found = foreach ($root in $roots) {
        $autodesk = Join-Path $root 'Autodesk'
        if (Test-Path -LiteralPath $autodesk) {
            Get-ChildItem -LiteralPath $autodesk -Directory -Filter 'AutoCAD 20*' | ForEach-Object {
                $exe = Join-Path $_.FullName 'accoreconsole.exe'
                if (($_.Name -match '^AutoCAD (\d{4})$') -and (Test-Path -LiteralPath $exe)) {
                    [pscustomobject]@{ Year = [int]$Matches[1]; Path = $exe }
                }
            }
        }
    }
    $found = @($found | Where-Object { $_.Year -ge 2025 })
    if ($Version) { $found = @($found | Where-Object { $_.Year -eq [int]$Version }) }
    $best = $found | Sort-Object -Property Year -Descending | Select-Object -First 1
    if (-not $best) {
        $what = if ($Version) { "AutoCAD $Version" } else { 'AutoCAD 2025 or later' }
        throw "accoreconsole.exe of $what not found in Program Files\Autodesk (give its path with -AutoCAD)."
    }
    return $best.Path
}

function ConvertTo-LispString {
    <#
    .SYNOPSIS
    A text as an AutoLISP string, between quotes, its backslashes and quotes escaped.

    .PARAMETER Text
    The text.
    #>
    param([string]$Text)

    return '"' + $Text.Replace('\', '\\').Replace('"', '\"') + '"'
}

function Read-ConsoleLog {
    <#
    .SYNOPSIS
    The text of the output of the Core Console: UTF-16 (a zero byte after most characters),
    or else the code page of Windows.

    .PARAMETER Path
    The file the output was written to.
    #>
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) { return '' }
    # Shared: Commands.ps1 reads the output of a console while the console writes it.
    $stream = [IO.FileStream]::new($Path, 'Open', 'Read', 'ReadWrite')
    try {
        $bytes = [byte[]]::new($stream.Length)
        $null = $stream.Read($bytes, 0, $bytes.Length)
    } finally {
        $stream.Dispose()
    }
    $zeros = 0
    for ($i = 1; $i -lt [Math]::Min($bytes.Length, 4000); $i += 2) { if ($bytes[$i] -eq 0) { $zeros++ } }
    $text = if ($zeros * 4 -gt [Math]::Min($bytes.Length, 4000)) {
        [Text.Encoding]::Unicode.GetString($bytes)
    } else {
        [Text.Encoding]::Default.GetString($bytes)
    }
    return ($text -replace "[`0`r$([char]0xFEFF)]", '')
}
