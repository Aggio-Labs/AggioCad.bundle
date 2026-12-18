# Run.ps1 - run the test bench of AggioCad in the AutoCAD Core Console (accoreconsole.exe)
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   powershell -ExecutionPolicy Bypass -File Installer\Console\Run.ps1 [-AutoCAD 2027] [-Filter "Csv*"]
#
# The Core Console is AutoCAD without its window, installed with every AutoCAD: it opens a
# drawing, runs a script and quits. This script writes that script (load Bench.lsp, run the
# tests of the Tests folder), runs it in a profile of its own, then prints the results.
# Works in Windows PowerShell 5.1 and PowerShell 7, on a computer with AutoCAD 2025 or later.

<#
.SYNOPSIS
Run the test bench of AggioCad in the AutoCAD Core Console.

.DESCRIPTION
Finds accoreconsole.exe of the most recent AutoCAD 2025 or later (or the one asked for),
copies a template of the bundle as the drawing to open, writes the script of the run, and
runs it in an isolated profile (its own user settings and support path, so the settings of
the AutoCAD of the user are never changed). The script loads Installer\Console\Bench.lsp,
which loads AggioCad.Core.dll, starts AggioCad as a drawing that opens, then runs the tests
of Installer\Console\Tests. The results (results.txt), the output of the console
(console.log) and the files the tests wrote stay in %TEMP%\AggioCad\Bench until the next
run. The exit code is 0 when every test passed or was skipped, 1 otherwise.

.PARAMETER AutoCAD
The year of the AutoCAD to run (2027), or the full path of an accoreconsole.exe. By
default, the most recent AutoCAD 2025 or later installed in Program Files\Autodesk.

.PARAMETER Filter
The tests to run, a pattern of wcmatch on "<group>: <name>", any case ("Csv*",
"Startup*,Core*"). Every test by default. Startup is needed by most of the others.

.PARAMETER Drawing
The drawing to open, copied first, never changed. By default the template
Contents\Resources\Res\Templates\Model\Acad (Metric Ctb).dwt of the bundle.

.PARAMETER Product
The product of AutoCAD to start, given to /product (ARCH for AutoCAD Architecture). By
default the Core Console starts plain AutoCAD, faster.

.PARAMETER NoCore
Do not load AggioCad.Core.dll: the Lisp reads the data files itself, as without the core.

.PARAMETER TimeoutSec
The time the run may take, in seconds: past it, the Core Console is stopped (a prompt
waiting for an answer the script cannot give). 600 by default.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File Installer\Console\Run.ps1

Every test, in the most recent AutoCAD.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File Installer\Console\Run.ps1 -AutoCAD 2026 -Filter "Startup*,Csv*"

The startup and the CSV tests, in AutoCAD 2026.
#>

[CmdletBinding()]
param(
    [string]$AutoCAD,
    [string]$Filter = '*',
    [string]$Drawing,
    [string]$Product,
    [switch]$NoCore,
    [int]$TimeoutSec = 600
)

$ErrorActionPreference = 'Stop'
$bundle = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$work = Join-Path $env:TEMP 'AggioCad\Bench'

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
    $bytes = [IO.File]::ReadAllBytes($Path)
    $zeros = 0
    for ($i = 1; $i -lt [Math]::Min($bytes.Length, 4000); $i += 2) { if ($bytes[$i] -eq 0) { $zeros++ } }
    $text = if ($zeros * 4 -gt [Math]::Min($bytes.Length, 4000)) {
        [Text.Encoding]::Unicode.GetString($bytes)
    } else {
        [Text.Encoding]::Default.GetString($bytes)
    }
    return ($text -replace "[`0`r$([char]0xFEFF)]", '')
}

# The Core Console and the drawing:
$exe = Find-CoreConsole -Version $AutoCAD
if (-not $Drawing) {
    $Drawing = Join-Path $bundle 'Contents\Resources\Res\Templates\Model\Acad (Metric Ctb).dwt'
}
if (-not (Test-Path -LiteralPath $Drawing -PathType Leaf)) { throw "Drawing not found: $Drawing" }

# A clean folder for the run: its drawing, script, results, output and isolated profile:
if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
New-Item -ItemType Directory -Force -Path (Join-Path $work 'Profile') | Out-Null
$dwg = Join-Path $work 'Bench.dwg'
$scr = Join-Path $work 'Bench.scr'
$results = Join-Path $work 'results.txt'
$log = Join-Path $work 'console.log'
$errLog = Join-Path $work 'console-errors.log'
$empty = Join-Path $work 'empty.txt'
Copy-Item -LiteralPath $Drawing -Destination $dwg
Set-Content -LiteralPath $empty -Value '' -NoNewline
Set-Content -LiteralPath $results -Value '' -NoNewline

# The script: no blank line (Enter would repeat the last command); the drawing is changed
# last, so that QUIT always asks to discard it and _Y answers. SECURELOAD is 0 in the
# isolated profile only: the bundle is not one of its trusted locations. APPAUTOLOAD 0, kept
# by the isolated profile, stops the autoloader from adding the AggioCad installed in
# ApplicationPlugins in the next runs (Bench.lsp also leaves its folders out of the support
# path, and runs no test when its AGLB.txt is still found first).
$core = if ($NoCore) { 'nil' } else { 'T' }
$values = @(
    (ConvertTo-LispString $bundle)
    (ConvertTo-LispString $work)
    (ConvertTo-LispString $results)
    (ConvertTo-LispString $Filter)
    $core
)
$globals = '(setq *bench:root* {0} *bench:work* {1} *bench:out* {2} *bench:filter* {3} *bench:core* {4})' -f $values
$lines = @(
    '(setvar "CMDECHO" 0)'
    '(setvar "FILEDIA" 0)'
    '(setvar "SECURELOAD" 0)'
    '(setvar "APPAUTOLOAD" 0)'
    $globals
    ('(load {0})' -f (ConvertTo-LispString (Join-Path $PSScriptRoot 'Bench.lsp')))
    '(Bench:Main)'
    '(setvar "USERR1" (getvar "DATE"))'
    '_.QUIT'
    '_Y'
)
[IO.File]::WriteAllText($scr, ($lines -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding $false))

# Run it:
$arguments = @('/i', "`"$dwg`"", '/s', "`"$scr`"", '/l', 'en-US', '/isolate', 'AggioCadBench', "`"$(Join-Path $work 'Profile')`"")
if ($Product) { $arguments += @('/product', $Product) }
Write-Host "AggioCad test bench: $exe"
Write-Host "Bundle: $bundle"
$started = Get-Date
# One string: Windows PowerShell and PowerShell 7 join an array of arguments differently.
# In the folder of the run: AutoCAD writes its ErrorReports folder in the current folder.
$process = Start-Process -FilePath $exe -ArgumentList ($arguments -join ' ') -NoNewWindow -PassThru `
    -WorkingDirectory $work -RedirectStandardOutput $log -RedirectStandardError $errLog -RedirectStandardInput $empty
$null = $process.Handle
$timedOut = -not $process.WaitForExit($TimeoutSec * 1000)
if ($timedOut) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
$seconds = [int]((Get-Date) - $started).TotalSeconds

# The results, a line per test (see Bench.lsp):
$rows = @(Get-Content -LiteralPath $results -Encoding UTF8 | Where-Object { $_ } | ForEach-Object {
        $cells = $_ -split "`t", 5
        [pscustomobject]@{ Status = $cells[0]; Group = $cells[1]; Name = $cells[2]; Ms = $cells[3]; Message = $cells[4] }
    })
$infos = @($rows | Where-Object { $_.Status -eq 'INFO' })
$tests = @($rows | Where-Object { $_.Status -in 'PASS', 'FAIL', 'ERROR', 'SKIP' })
$ended = [bool]($rows | Where-Object { $_.Status -eq 'END' })

Write-Host ''
foreach ($info in $infos) { Write-Host ("  {0}: {1}" -f $info.Name, $info.Message) -ForegroundColor DarkGray }
Write-Host ''
foreach ($test in $tests | Where-Object { $_.Status -in 'FAIL', 'ERROR' }) {
    Write-Host ("{0,-5} {1}: {2}" -f $test.Status, $test.Group, $test.Name) -ForegroundColor Red
    Write-Host ("      {0}" -f $test.Message)
}
$count = @{}
foreach ($status in 'PASS', 'FAIL', 'ERROR', 'SKIP') { $count[$status] = @($tests | Where-Object { $_.Status -eq $status }).Count }
if ($count.SKIP) {
    Write-Host ''
    $tests | Where-Object { $_.Status -eq 'SKIP' } | Group-Object -Property Message | ForEach-Object {
        Write-Host ("SKIP  {0} test(s): {1}" -f $_.Count, $_.Name) -ForegroundColor Yellow
    }
}

if (-not $ended) {
    $running = $rows | Where-Object { $_.Status -eq 'RUN' } | Select-Object -Last 1
    $why = if ($timedOut) { "stopped after $TimeoutSec s" } else { "quit (exit code $($process.ExitCode))" }
    Write-Host ''
    Write-Host "The Core Console $why before the end of the bench." -ForegroundColor Red
    if ($running) { Write-Host ("Running: {0}: {1}" -f $running.Group, $running.Name) -ForegroundColor Red }
    Write-Host 'The end of its output:'
    (Read-ConsoleLog -Path $log) -split "`n" | Where-Object { $_.Trim() } | Select-Object -Last 25 |
        ForEach-Object { Write-Host "  $_" }
}

Write-Host ''
$color = if ($ended -and -not $count.FAIL -and -not $count.ERROR) { 'Green' } else { 'Red' }
Write-Host ("{0} passed, {1} failed, {2} errors, {3} skipped, in {4} s" -f
    $count.PASS, $count.FAIL, $count.ERROR, $count.SKIP, $seconds) -ForegroundColor $color
Write-Host "Results: $results"
Write-Host "Output of the console: $log"
if ($color -eq 'Green') { exit 0 } else { exit 1 }
