# AggioCad

Instructions for any AI model or coding agent working in this repository (Claude
Code, Codex, Cursor, Copilot, Gemini...). There is no `CLAUDE.md`: Claude Code
reads this file too, so every model reads the same rules.

AggioCad is a plugin for AutoCAD 2025 and later, by Aggio Labs: AutoLISP
programs and .NET 8/10 plugins (C#, WPF), installed as `AggioCad.bundle`. Its
tools come in modules (`Contents\Modules\<Module>`: DynALisp, LeeMac, gileCAD)
loaded by the host (`Contents\Resources`). Many names inside the code still say
DynALisp (`Dynalisp*` settings, `DynALisp.*.dll`, `Dyl-*` commands): that is
expected, see *AggioCad And DynALisp* in the conventions.

## Read the conventions first

- **[Conventions/README.md](Conventions/README.md)** is the core: the rules
  every program, window, setting and data file follows. Read it before any
  change.
- The **conventions of Aggio Labs**, in
  <https://github.com/Aggio-Labs/.github/tree/main/conventions>: Git, Files,
  Markdown, and those of the languages used here (C#, Python, AutoLISP, HTML,
  CSS, PowerShell). Their settings are copied here (`.editorconfig`,
  `.gitattributes`, `.github/linters`); the core says what AggioCad adds.
- The larger topics (modules, presets and materials, windows, docs, ribbon,
  versions, Claude, simulation, project files, spell dictionaries) keep their
  full rules in a file of their own, `Conventions\<Topic>.md`, listed in the
  table at the top of the core. Read the file of a topic before changing
  anything it covers, even when its summary in the core seems enough.
- When a new convention is agreed (a rule for how programs, windows, settings or
  data files are made), add it to the core, or to the file of its topic, in its
  section and with the reason for it, in the same change. A rule every change
  must know goes in the core, with a line in the summary of its topic when it
  has one. These files are the reference for the conventions: keep them up to
  date when one changes.
- The rules live in the conventions, never in this file: it only says where to
  find them.

## Checks to run

AutoCAD does not run here: a change is tried in AutoCAD by a person. Run what
applies before each commit; `.github/workflows/checks.yml` runs them all but
the C# (built by the workflow of each plugin) on each push:

- `npx editorconfig-checker@latest -disable-max-line-length
  -disable-indent-size` (Node 24): the encoding, line ends, tabs, final line
  end and trailing spaces of every file, by `.editorconfig`.
- `python Installer/Check/Boundary.py`: the crossings between the host and the
  modules (`--write` when one is taken away).
- `python Installer/Check/Lisp.py` after changing AutoLISP code: the header of
  each file, the `;;;` block above each function, the parentheses, the
  international command names, and the variables a function sets without
  declaring them (`--write` when one is taken away).
- `python Installer/Docs/BuildDocs.py` after adding, moving or translating a
  docs page, or changing a command or a default alias; `--check` only checks.
- `python Installer/Ribbon/BuildRibbon.py` after changing a `Ribbon.csv` (needs
  `pillow`).
- `ruff check --config .github/linters/ruff.toml . .vscode/lmsnippets.py` and
  `ruff format --check` with the same arguments after changing a Python file
  (Ruff skips the hidden `.vscode` folder unless it is named); every script
  prints its use with `--help`.
- `npx markdownlint-cli2@latest "**/*.md"` after changing a Markdown file (the
  Markdown convention of Aggio Labs, `conventions/Markdown.md` of
  `Aggio-Labs/.github`, and *Markdown* in the conventions).
- `stylelint --config .github/linters/.stylelintrc.json --config-basedir
  "$(npm root -g)" "**/*.css"` after changing `docs.css` (`npm install
  --global stylelint stylelint-config-standard` once).
- `npx html-validate@latest --config .github/linters/.htmlvalidate.json --ext
  htm,html Contents` after changing a page (`.htmlvalidateignore` leaves out
  the pages of Lee Mac's functions, not clean yet, and those of AutoCAD's
  templates).
- `Invoke-ScriptAnalyzer -Path Installer -Recurse -Settings
  .github/linters/PSScriptAnalyzerSettings.psd1` after changing `Build.ps1`;
  `Get-Help Installer\Build.ps1` shows its use.
- `dotnet test Installer/Core/Tests` and `dotnet test
  Installer/Simulation/Tests`; `dotnet build Installer/<Plugin> -c Debug` for a
  .NET plugin changed.
- On a computer with AutoCAD 2025 or later only, not here: the console test
  bench, `powershell -ExecutionPolicy Bypass -File Installer/Console/Run.ps1`,
  after changing AutoLISP code or a data file (*Tests* in the conventions);
  `Installer/Console/Commands.ps1` runs every command once.

## Work and commits

Follow the Git convention of Aggio Labs and the *Git* section of the core: work
goes on a branch made from `main` (`feature/`, `fix/`, `refactor/`, `docs/`,
`chore/`), one commit per step that leaves AggioCad loading, files staged by
path, never a force push. Merging into `main` and tagging a release are the
owner's call. Each pull request adds its section to
`Installer/Docs/CHANGELOG.dev.md`, and a change users see adds its entry to
`CHANGELOG.md` and `CHANGELOG.fr.md`.

The User Guide is in English and French; the Developer docs, the code and this
file are in English only.

## The core of the conventions

@Conventions/README.md
