# Commands.ps1 - run every command of AggioCad once, in the AutoCAD Core Console
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   powershell -ExecutionPolicy Bypass -File Installer\Console\Commands.ps1 [-AutoCAD 2027] [-Command "AGL-*"]
#
# A Core Console per command of the Startup Suite (Bench.lsp, then Commands.lsp): AggioCad
# starts as in a drawing that opens, the command runs, and the line BENCHINPUT answers its
# first question. Works in Windows PowerShell 5.1 and PowerShell 7, with AutoCAD 2025 or later.

<#
.SYNOPSIS
Run each command of AggioCad once in the AutoCAD Core Console, and list what each did.

.DESCRIPTION
Reads the commands of Contents\Resources\StartupSuite.csv whose module is committed with
the bundle (AggioCad, Dynalisp, LeeMac), then starts a Core Console per command, one at
a time by default, each in a folder and an isolated profile of its own, on a copy of the template of
the bundle. Each console starts AggioCad, then runs the command (Bench:CmdRun of
Commands.lsp). A command ends as:
  PASS   it ran to its end without asking anything;
  ASKS   it asked a question (the bench answers BENCHINPUT; the prompt is shown);
  SKIP   it needs ActiveX or a dialog box of the AutoCAD window, which the Core Console
         does not have;
  CRASH  the Core Console stopped on a fatal error of AutoCAD;
  ERROR  it stopped on an error, or the bench or the startup did;
  STUCK  the console was still running at the time limit, or quit, without a question seen.
The list is written to commands.txt in %TEMP%\AggioCad\Commands, with each folder of a
command (script, results, console.log). The error reports of AutoCAD a crash opens, and
the programs a command opens (a report in the text editor), are closed as each console
ends. The exit code is 0 when no command ended in CRASH, ERROR or STUCK, 1 otherwise. The commands run in the clone of the bundle: they may change its
User folder and its data files, never the AutoCAD installed nor its settings.

.PARAMETER AutoCAD
The year of the AutoCAD to run (2027), or the full path of an accoreconsole.exe. By
default, the most recent AutoCAD 2025 or later installed in Program Files\Autodesk.

.PARAMETER Command
The commands to run, a pattern of -like on their name without C: ("AGL-*", "DYL-LAYER*").
Every command by default.

.PARAMETER Exclude
The commands never run, patterns of -like: by default those that print or publish, and
those that write the registry of the AutoCAD of the user (file preferences).

.PARAMETER Jobs
How many Core Consoles run at once: 1 by default, 4 at most (each crash opens an error
report of AutoCAD until it is closed).

.PARAMETER MaxCrashes
The run stops once this many consoles crashed (5 by default): the commands not run yet
are left out of the list.

.PARAMETER TimeoutSec
The time a command may take, startup included, in seconds: past it, its console is
stopped. 45 by default.

.PARAMETER Product
The product of AutoCAD to start, given to /product (ARCH for AutoCAD Architecture).

.PARAMETER NoCore
Do not load AggioCad.Core.dll.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File Installer\Console\Commands.ps1

Every command, in the most recent AutoCAD.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File Installer\Console\Commands.ps1 -Command "DYL-LAYER*" -Jobs 2

The layer commands of the Dynalisp module, two consoles at once.
#>

[CmdletBinding()]
param(
    [string]$AutoCAD,
    [string]$Command = '*',
    [string[]]$Exclude = @('*PLOT*', 'PUBLISH*', 'AGL-SETFILEPREFS*', 'DYL-DICTIONARY*'),
    [ValidateRange(1, 4)]
    [int]$Jobs = 1,
    [int]$MaxCrashes = 5,
    [int]$TimeoutSec = 45,
    [string]$Product,
    [switch]$NoCore
)

$ErrorActionPreference = 'Stop'
$bundle = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$work = Join-Path $env:TEMP 'AggioCad\Commands'

# Find-CoreConsole, ConvertTo-LispString, Read-ConsoleLog:
. (Join-Path $PSScriptRoot 'Common.ps1')

function Get-SuiteCommand {
    <#
    .SYNOPSIS
    The commands of the Startup Suite of the bundle whose module is committed with it.

    .PARAMETER Bundle
    The folder of the bundle.
    #>
    param([string]$Bundle)

    $roots = @{ AggioCad = 'Contents\Resources'; Dynalisp = 'Contents\Modules\Dynalisp'; LeeMac = 'Contents\Modules\LeeMac' }
    $seen = @{}
    Import-Csv -LiteralPath (Join-Path $Bundle 'Contents\Resources\StartupSuite.csv') -Delimiter ';' | ForEach-Object {
        $root = $roots[$_.Module]
        $name = ($_.Command -replace '^[Cc]:', '').ToUpperInvariant()
        if ($root -and ($_.Command -match '^[Cc]:') -and -not $seen[$name]) {
            $seen[$name] = $true
            $rel = $_.Path.Substring($_.Module.Length).TrimStart('\')
            [pscustomobject]@{ Name = $name; Module = $_.Module; File = (Join-Path (Join-Path $Bundle $root) $rel) }
        }
    }
}

function Stop-BenchWindow {
    <#
    .SYNOPSIS
    Close what the consoles of the run left open: the error reports of AutoCAD
    (cer_dialog.exe, whose options file is in a profile of the run) and the programs a
    command opened (a report in the text editor), children of a console of the run.

    .PARAMETER Work
    The folder of the run.

    .PARAMETER Consoles
    The ids of the consoles started by the run.

    .OUTPUTS
    The number of error reports closed.
    #>
    [CmdletBinding(SupportsShouldProcess)]
    [OutputType([int])]
    param([string]$Work, [Collections.Generic.HashSet[int]]$Consoles)

    if (-not (Get-Command -Name Get-CimInstance -ErrorAction SilentlyContinue)) { return 0 }
    $all = @(Get-CimInstance -ClassName Win32_Process -ErrorAction SilentlyContinue)
    $stray = $all | Where-Object {
        (($_.Name -eq 'cer_dialog.exe') -and ("$($_.CommandLine)" -like "*$Work*")) -or
        ($Consoles.Contains([int]$_.ParentProcessId) -and $_.Name -notin 'accoreconsole.exe', 'conhost.exe')
    }
    $reports = 0
    foreach ($process in $stray) {
        if ($PSCmdlet.ShouldProcess("$($process.Name) $($process.ProcessId)", 'Stop')) {
            Stop-Process -Id $process.ProcessId -Force -ErrorAction SilentlyContinue
            if ($process.Name -eq 'cer_dialog.exe') { $reports++ }
        }
    }
    return $reports
}

function Get-CommandResult {
    <#
    .SYNOPSIS
    What a command did, from the results and the output of its console.

    .PARAMETER Run
    The run of the command: Name, Module, Dir, TimedOut, ExitCode.
    #>
    param($Run)

    $rows = @()
    $results = Join-Path $Run.Dir 'results.txt'
    if (Test-Path -LiteralPath $results) {
        $rows = @(Get-Content -LiteralPath $results -Encoding UTF8 | Where-Object { $_ } | ForEach-Object {
                $cells = $_ -split "`t", 5
                [pscustomobject]@{ Status = $cells[0]; Group = $cells[1]; Ms = $cells[3]; Message = $cells[4] }
            })
    }
    $text = Read-ConsoleLog -Path (Join-Path $Run.Dir 'console.log')
    $lines = @($text -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $start = [array]::FindIndex([string[]]$lines, [Predicate[string]] { param($l) $l -like '<<BENCH RUN *' })
    $done = [array]::FindIndex([string[]]$lines, [Predicate[string]] { param($l) $l -eq '<<BENCH DONE>>' })
    $last = if ($done -ge 0) { $done } else { $lines.Count }
    $result = $rows | Where-Object { $_.Group -eq 'Command' -and $_.Status -in 'PASS', 'ERROR', 'SKIP' } | Select-Object -Last 1
    $asked = $null
    if ($start -ge 0) {
        $asked = $lines[($start + 1)..([Math]::Max($start + 1, $last - 1))] | Where-Object { $_ -match 'BENCHINPUT' } |
            Select-Object -First 1
    }
    $ran = [bool]($rows | Where-Object { $_.Status -eq 'RUN' })
    $fatal = $lines | Where-Object { $_ -match 'FATAL ERROR|Unhandled .*Exception' } | Select-Object -First 1
    $windowOnly = 'INITDIA|STARTAPP|ACAD_COLORDLG|ACAD_TRUECOLORDLG|ACAD_HELPDLG'
    $status, $message = if ($fatal -and -not $result) {
        'CRASH', $fatal
    } elseif ($asked -and $start -lt $last) {
        'ASKS', ($asked -replace '\s*BENCHINPUT.*$', '')
    } elseif ($result) {
        $result.Status, $result.Message
    } elseif ($start -ge 0 -and ($errorLine = $lines[$start..($lines.Count - 1)] | Where-Object { $_ -match 'error' } | Select-Object -First 1)) {
        if ($errorLine -match 'VLA-OBJECT|VLAX-') { 'SKIP', "needs ActiveX, missing in the Core Console ($errorLine)" }
        elseif ($errorLine -match $windowOnly) { 'SKIP', "needs the AutoCAD window, missing in the Core Console ($errorLine)" }
        else { 'ERROR', $errorLine }
    } elseif ($Run.TimedOut) {
        'STUCK', ("still running after {0} s; last output: {1}" -f $TimeoutSec, ($lines | Select-Object -Last 1))
    } elseif (-not $ran) {
        'ERROR', ("did not start (exit code {0}); last output: {1}" -f $Run.ExitCode, ($lines | Select-Object -Last 1))
    } else {
        'STUCK', ("the console quit (exit code {0}); last output: {1}" -f $Run.ExitCode, ($lines | Select-Object -Last 1))
    }
    $ms = if ($result) { $result.Ms } else { '' }
    [pscustomobject]@{ Status = $status; Name = $Run.Name; Module = $Run.Module; Ms = $ms; Message = "$message".Trim() }
}

# The Core Console, the drawing and the commands:
$exe = Find-CoreConsole -Version $AutoCAD
$drawing = Join-Path $bundle 'Contents\Resources\Res\Templates\Model\Acad (Metric Ctb).dwt'
$commands = @(Get-SuiteCommand -Bundle $bundle | Where-Object {
        $name = $_.Name
        ($name -like $Command) -and -not ($Exclude | Where-Object { $name -like $_ })
    })
if (-not $commands) { throw "No command of the Startup Suite matches $Command." }

if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
New-Item -ItemType Directory -Force -Path $work | Out-Null
$core = if ($NoCore) { 'nil' } else { 'T' }

Write-Host "AggioCad commands: $exe"
Write-Host "Bundle: $bundle"
Write-Host ("{0} commands, {1} at once, {2} s each at most, stopped after {3} crashes" -f
    $commands.Count, $Jobs, $TimeoutSec, $MaxCrashes)
$started = Get-Date

# Each command in its folder; the consoles of one job slot share its isolated profile:
$queue = [Collections.Generic.Queue[object]]::new()
foreach ($cmd in $commands) { $queue.Enqueue($cmd) }
$running = @{}
$runs = [Collections.Generic.List[object]]::new()
$free = [Collections.Generic.Queue[int]]::new()
$consoles = [Collections.Generic.HashSet[int]]::new()
$crashes = 0
for ($slot = 1; $slot -le $Jobs; $slot++) {
    $free.Enqueue($slot)
    New-Item -ItemType Directory -Force -Path (Join-Path $work "Profile$slot") | Out-Null
}
while ($queue.Count -or $running.Count) {
    while ($queue.Count -and $free.Count) {
        $cmd = $queue.Dequeue()
        $slot = $free.Dequeue()
        $dir = Join-Path $work ('Cmd\' + ($cmd.Name -replace '[^A-Za-z0-9_.+-]', '_'))
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        $dwg = Join-Path $dir 'Bench.dwg'
        Copy-Item -LiteralPath $drawing -Destination $dwg
        $values = @(
            (ConvertTo-LispString $bundle)
            (ConvertTo-LispString $dir)
            (ConvertTo-LispString (Join-Path $dir 'results.txt'))
            $core
        )
        $lines = @(
            '(setvar "CMDECHO" 0)'
            '(setvar "FILEDIA" 0)'
            '(setvar "SECURELOAD" 0)'
            '(setvar "APPAUTOLOAD" 0)'
            ('(setq *bench:root* {0} *bench:work* {1} *bench:out* {2} *bench:filter* "*" *bench:core* {3})' -f $values)
            ('(load {0})' -f (ConvertTo-LispString (Join-Path $PSScriptRoot 'Bench.lsp')))
            ('(load {0})' -f (ConvertTo-LispString (Join-Path $PSScriptRoot 'Commands.lsp')))
            ('(Bench:CmdRun {0})' -f (ConvertTo-LispString $cmd.Name))
            'BENCHINPUT'
            '_.QUIT'
            '_Y'
        )
        $scr = Join-Path $dir 'Bench.scr'
        [IO.File]::WriteAllText($scr, ($lines -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding $false))
        $arguments = @('/i', "`"$dwg`"", '/s', "`"$scr`"", '/l', 'en-US', '/isolate', "AggioCadBench$slot", "`"$(Join-Path $work "Profile$slot")`"")
        if ($Product) { $arguments += @('/product', $Product) }
        # Its input stays open and empty: a Core Console that reaches the end of its script
        # and of an input already closed while a command still asks crashes (Access
        # Violation); this one waits instead, and is stopped once it asked (Stop-Process
        # opens no error report).
        $info = [Diagnostics.ProcessStartInfo]::new($exe, ($arguments -join ' '))
        $info.UseShellExecute = $false
        $info.CreateNoWindow = $true
        $info.WorkingDirectory = $dir
        $info.RedirectStandardInput = $true
        $info.RedirectStandardOutput = $true
        $info.RedirectStandardError = $true
        $process = [Diagnostics.Process]::Start($info)
        # Shared for reading: the loop below reads it while the console writes it.
        $out = [IO.FileStream]::new((Join-Path $dir 'console.log'), 'Create', 'Write', 'ReadWrite')
        $err = [IO.FileStream]::new((Join-Path $dir 'console-errors.log'), 'Create', 'Write', 'ReadWrite')
        $copies = @($process.StandardOutput.BaseStream.CopyToAsync($out), $process.StandardError.BaseStream.CopyToAsync($err))
        $null = $consoles.Add($process.Id)
        $running[$process.Id] = [pscustomobject]@{
            Name = $cmd.Name; Module = $cmd.Module; Dir = $dir; Slot = $slot; Process = $process
            Start = Get-Date; TimedOut = $false; ExitCode = $null; AskedAt = $null; Asked = $false
            Out = $out; Err = $err; Copies = $copies; Checked = Get-Date
        }
    }
    Start-Sleep -Milliseconds 250
    $ended = $false
    foreach ($id in @($running.Keys)) {
        $run = $running[$id]
        # A command that asked (BENCHINPUT echoed after <<BENCH RUN, no <<BENCH DONE>>) is
        # stopped 2 s later, without waiting for the time limit:
        if (-not $run.Process.HasExited -and ((Get-Date) - $run.Checked).TotalSeconds -ge 1) {
            $run.Checked = Get-Date
            $run.Out.Flush()
            $text = Read-ConsoleLog -Path (Join-Path $run.Dir 'console.log')
            $at = $text.IndexOf('<<BENCH RUN')
            if ($at -ge 0 -and $text.IndexOf('BENCHINPUT', $at) -gt $at -and $text.IndexOf('<<BENCH DONE>>', $at) -lt 0) {
                if (-not $run.AskedAt) { $run.AskedAt = Get-Date }
                elseif (((Get-Date) - $run.AskedAt).TotalSeconds -ge 2) {
                    Stop-Process -Id $id -Force -ErrorAction SilentlyContinue
                    $run.Asked = $true
                    $null = $run.Process.WaitForExit(5000)
                }
            }
        }
        if (-not $run.Process.HasExited -and ((Get-Date) - $run.Start).TotalSeconds -gt $TimeoutSec) {
            Stop-Process -Id $id -Force -ErrorAction SilentlyContinue
            $run.TimedOut = $true
            $null = $run.Process.WaitForExit(5000)
        }
        if ($run.Process.HasExited) {
            $ended = $true
            $null = [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$run.Copies, 5000)
            $run.Out.Dispose()
            $run.Err.Dispose()
            $run.ExitCode = $run.Process.ExitCode
            $running.Remove($id)
            $free.Enqueue($run.Slot)
            $runs.Add($run)
            Write-Progress -Activity 'AggioCad commands' -Status $run.Name -PercentComplete (100 * $runs.Count / $commands.Count)
        }
    }
    if ($ended) { $crashes += Stop-BenchWindow -Work $work -Consoles $consoles }
    if ($crashes -ge $MaxCrashes -and $queue.Count) {
        Write-Host ("Stopped after {0} crashes: {1} commands not run." -f $crashes, $queue.Count) -ForegroundColor Red
        $queue.Clear()
    }
}
Start-Sleep -Seconds 2
$null = Stop-BenchWindow -Work $work -Consoles $consoles
Write-Progress -Activity 'AggioCad commands' -Completed
$seconds = [int]((Get-Date) - $started).TotalSeconds

# The list, in the order of the Startup Suite:
$order = @{}
for ($i = 0; $i -lt $commands.Count; $i++) { $order[$commands[$i].Name] = $i }
$list = @($runs | ForEach-Object { Get-CommandResult -Run $_ } | Sort-Object -Property { $order[$_.Name] })
$file = Join-Path $work 'commands.txt'
$list | ForEach-Object { ($_.Status, $_.Name, $_.Module, $_.Ms, $_.Message) -join "`t" } |
    Set-Content -LiteralPath $file -Encoding UTF8

Write-Host ''
foreach ($row in $list | Where-Object { $_.Status -in 'CRASH', 'ERROR', 'STUCK' }) {
    Write-Host ("{0,-5} {1} ({2})" -f $row.Status, $row.Name, $row.Module) -ForegroundColor Red
    Write-Host ("      {0}" -f $row.Message)
}
$skips = @($list | Where-Object { $_.Status -eq 'SKIP' })
if ($skips) {
    Write-Host ''
    Write-Host ("SKIP  {0} command(s) need ActiveX or the AutoCAD window: {1}" -f $skips.Count, (($skips | ForEach-Object { $_.Name }) -join ', ')) -ForegroundColor Yellow
}
$count = @{}
foreach ($status in 'PASS', 'ASKS', 'SKIP', 'CRASH', 'ERROR', 'STUCK') { $count[$status] = @($list | Where-Object { $_.Status -eq $status }).Count }
Write-Host ''
$color = if ($count.CRASH -or $count.ERROR -or $count.STUCK) { 'Red' } else { 'Green' }
Write-Host ("{0} ran to their end, {1} asked a question, {2} skipped, {3} crashed AutoCAD, {4} errors, {5} stuck, in {6} s" -f
    $count.PASS, $count.ASKS, $count.SKIP, $count.CRASH, $count.ERROR, $count.STUCK, $seconds) -ForegroundColor $color
Write-Host "List: $file"
if ($color -eq 'Green') { exit 0 } else { exit 1 }
