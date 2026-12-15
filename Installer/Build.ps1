# Build.ps1 - build the AggioCad setup: Releases\AggioCad-Setup-<version>.exe
# Copyright (C) 2023  Samuel Martineau, GNU General Public License v3

<#
.SYNOPSIS
    Build the AggioCad setup: Releases\AggioCad-Setup-<version>.exe.

.DESCRIPTION
    The version is the AppVersion of PackageContents.xml, and CHANGELOG.md (What's New) must
    have its "## <version>" section (written to Releases\build\notes.md, the notes of the
    GitHub release, grouped by kind by Installer\Docs\BuildDocs.py --notes).

    The setup holds the files git knows (committed or new, never the ignored ones: User,
    MyTools...), without the dev files (Installer, .github, .vscode, Conventions, AGENTS.md, the
    settings of the editor and the linters) and without the Docs (User Guide) and DevDocs
    (Developer docs) folders of each module: the docs open on the website
    (Resources\DocsPages.txt, the list of its pages, is installed), and a git clone has them to
    edit: Installer\Docs\BuildDocs.py --check must find that list up to date.

    Needs git, Python 3 and Inno Setup 6. Works in Windows PowerShell 5.1 and PowerShell 7 (the
    release workflow runs it).

.PARAMETER Iscc
    The path of ISCC.exe, the compiler of Inno Setup, when it is neither on the PATH nor where
    Inno Setup 6 installs it.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Installer\Build.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Installer\Build.ps1 -Iscc "D:\Inno Setup 6\ISCC.exe"
#>

param([string]$Iscc)

$ErrorActionPreference = 'Stop'
$repo  = Split-Path $PSScriptRoot -Parent
$out   = Join-Path $repo 'Releases'
$build = Join-Path $out 'build'
$stage = Join-Path $build 'bundle'

# Version:
[xml]$pkg = Get-Content -Raw -LiteralPath (Join-Path $repo 'PackageContents.xml')
$version = $pkg.ApplicationPackage.AppVersion
if (-not $version) { throw 'No AppVersion in PackageContents.xml.' }

# The list of the pages of the docs website, installed in place of the Docs folders, must
# have every page (BuildDocs.py run and committed), or their Open Docs buttons are greyed out:
$python = @('python', 'py', 'python3') | Where-Object { Get-Command $_ -ErrorAction SilentlyContinue } | Select-Object -First 1
if (-not $python) { throw 'Python 3 not found: it checks the list of the docs pages (Installer\Docs\BuildDocs.py --check).' }
& $python (Join-Path $PSScriptRoot 'Docs\BuildDocs.py') --check
if ($LASTEXITCODE -ne 0) { throw 'The docs are not up to date: run python Installer\Docs\BuildDocs.py, then commit what it changed.' }

# What it brings, the section of the version in CHANGELOG.md (What's New), as the notes of
# the GitHub release: a heading per kind, a bullet per change, its pictures from the docs
# website at their true size (BuildDocs.py --notes):
if (Test-Path -LiteralPath $build) { Remove-Item -LiteralPath $build -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
& $python (Join-Path $PSScriptRoot 'Docs\BuildDocs.py') --notes $version (Join-Path $build 'notes.md')
if ($LASTEXITCODE -ne 0) { throw "CHANGELOG.md has no notes for version $version (a '## $version' section)." }

# ISCC.exe of Inno Setup 6:
if (-not $Iscc) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    $Iscc = @(
        $(if ($cmd) { $cmd.Source })
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}
if (-not $Iscc) { throw 'Inno Setup 6 not found (https://jrsoftware.org/isinfo.php, or winget install JRSoftware.InnoSetup).' }

# Stage the files:
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$devOnly = '^(\.github|\.vscode|Installer|Releases|Conventions)/|^Contents/Modules/[^/]+/(Docs|DevDocs)/|^(\.gitignore|\.gitattributes|\.editorconfig|\.markdownlint\.jsonc|AGENTS\.md|CLAUDE\.md)$'
$files = git -C $repo -c core.quotepath=false ls-files --cached --others --exclude-standard
if ($LASTEXITCODE -ne 0) { throw 'git ls-files failed.' }
$count = 0
foreach ($f in ($files | Where-Object { $_ -notmatch $devOnly } | Sort-Object -Unique)) {
    $src = Join-Path $repo $f
    if (Test-Path -LiteralPath $src -PathType Leaf) {
        $dst = Join-Path $stage $f
        New-Item -ItemType Directory -Force -Path (Split-Path $dst) | Out-Null
        Copy-Item -LiteralPath $src -Destination $dst
        $count++
    }
}

# The modules shipped: removed by an update before the new files are copied, and told
# from the user's own modules (MyTools...), saved by the uninstall:
$shipped = @(Get-ChildItem -LiteralPath (Join-Path $stage 'Contents\Modules') -Directory | ForEach-Object { $_.Name })
$modules = $shipped | ForEach-Object { 'Type: filesandordirs; Name: "{app}\Contents\Modules\' + $_ + '"' }
Set-Content -LiteralPath (Join-Path $build 'Modules.iss') -Value $modules -Encoding ASCII

Write-Host "AggioCad $version : $count files staged, building the setup..."
& $Iscc /Q "/DAppVersion=$version" "/DStageDir=$stage" "/DBuildDir=$build" "/DShippedModules=$($shipped -join ';')" "/DOutDir=$out" (Join-Path $PSScriptRoot 'AggioCad.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)." }
Write-Host "Built: $(Join-Path $out "AggioCad-Setup-$version.exe")"
