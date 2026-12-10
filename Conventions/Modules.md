# Modules

The Modules conventions of AggioCad, part of the [AggioCad Conventions](../CONVENTIONS.md): read before changing what the AggioCad host gives a module, what a module asks of the host, or before moving a file between them. When a new convention of this topic is agreed, add it here, with the reason for it.

## Host And Modules

- **AggioCad is the host**: it loads the modules and gives them what they share (the Startup Suite, the Settings, the user files, the windows, the docs, the updates, the .NET core), and it holds the tools that are part of the product: Quick Draw and the preset tools (Quick Shape, the materials, the hatch presets, the Manager, the Gallery), the simulation, the drawing standards (layer keys, object layer keys, phases, draw order), the output (Command Optimizer, Prep Drawing), the revisions, the environment (system variables, file preferences, units, grid) and `Dyl-Diagnostics`.
- **A module is a folder of `Contents\Modules`** that the host loads: **DynALisp** (`Modules\Dynalisp`), the small Lisp programs a user reads and changes; **LeeMac**, the sample module; **gileCAD**, a library; **MyTools**, the user's own (never committed).
- A part goes to **DynALisp** only when it meets the four conditions below; otherwise it is part of the host:
  1. It is Lisp only, with no plugin or .NET code of its own.
  2. Nothing else depends on it: neither the host nor an App outside its own file.
  3. It has no startup step, no setting of the Settings window, no reactor and no tab of the Manager.
  4. A user can change it and load it again (`Dyl-Reload`) without building anything.
  A window of its own (a `.xaml` of its `Res`) is allowed: it is shown through the host API.
- **Until the split is done**, the files of the host still kept in the folder of the Dynalisp module are listed in `HOST_IN_MODULE` of `Installer\Check\Boundary.py`; the commit that moves one to the host removes its line.

*Why: Samuel keeps DynALisp for the small Lisp programs that are easy to change, apart from the product (2026-12-03); the tools that moved to .NET, or that other parts use, belong with the core they depend on (decided by Samuel, 2026-12-03: Quick Draw, the materials, the Manager and the simulation go to the host).*

## The Boundary

- **The host never names a module**: no function, file, folder or path variable of a module (`*dyl:dyl`, `*dyl:dylres`, `*dyl:apps`, `*dyl:lmapps`, `*dyl:custom`) in its Lisp, no module folder in its plugins (`"Modules", "Dynalisp"`), no command of a module on its ribbon. What a module brings (its paths, its ribbon, its section of `Dyl-Diagnostics`, its steps of the output prep) it declares in its manifest, and the host calls it from there.
- **A module calls only the host API** (the table below), never another function of the host (`Dyl:SuiteBuild`, `MAJ:*`, a `Remote>>` function of a host tool...). What it needs that the API does not give, it keeps a copy of (a short list function), or the API gets it, in a change of this file.
- A module never calls another module, except a library module (LeeMac, gileCAD) loaded on demand by the host; the Dynalisp module never does (see [Folders](../CONVENTIONS.md#folders)).
- **`Installer\Check\Boundary.py` finds every crossing** (a host call into a module, a module call outside the API, a module path named by the host, a module command on the host ribbon), compared with the list of those known, `Installer\Check\Boundary.txt`. Run it before each commit that touches the host or a module: a new crossing is refused (fixed before the commit), and a crossing taken away is taken out of the list in the same commit (`--write`).

*Why: the host and a module that reach into each other cannot be changed apart: a function renamed in one breaks the other, and a module cannot be added, removed or shared on its own. A call through one written list keeps the passage between them single and seen, and a script that refuses a new crossing keeps the boundary from coming back after the split.*

## Host API

What the host gives a module. Each function keeps its present name until the step of the split that publishes the API under the `Agl:` prefix (the second column); the present name then stays for the code of the host only.

| Function | Published as | What it gives |
|---|---|---|
| `Dyl:UserFile` | `Agl:UserFile` | The file to read: the user's copy of a data file of the module, else its default (see [User Files](../CONVENTIONS.md#user-files)) |
| `Dyl:UserFileW` | `Agl:UserFileW` | The file to write: the user's copy, its folders made |
| `Dyl:UserPath` | `Agl:UserPath` | The path of the user's copy of a file under `Contents` |
| `Dyl:UserDir` | `Agl:UserDir` | The folder to read: the user's copy of a folder of the module, else its default |
| `Dyl:UserDirW` | `Agl:UserDirW` | The folder to write: the user's copy, made from the default the first time |
| `Remote>>Dyl:CsvRead` | `Agl:CsvRead` | The rows of a CSV file, read once per session by the .NET core |
| `Remote>>Dyl:CsvHead` | `Agl:CsvHead` | The names of the header of a CSV file |
| `Remote>>Dyl:CsvWrite` | `Agl:CsvWrite` | Writes the rows of a CSV file and tells the .NET core |
| `Dyl:WinShow` | `Agl:WinShow` | Shows a window (a `.xaml` of the `Res` of the module) with its values, returns the button and the values |
| `Dyl:WinGet` | `Agl:WinGet` | A value of the window returned |
| `Dyl:WinIdx` | `Agl:WinIdx` | The index picked in a list of the window returned |
| `Dyl:WinOn-p` | `Agl:WinOn-p` | Whether a check box of the window returned is checked |
| `Dyl:WinList` | `Agl:WinList` | The values of a list to show, and the index picked |
| `Dyl:WinTog` | `Agl:WinTog` | The value of a check box to show |
| `Dyl:WinOff` | `Agl:WinOff` | The values that grey out controls of the window shown |
| `Dyl:Ask` | `Agl:Ask` | Asks a question in a window of AggioCad, returns T for its Yes button |
| `Dyl:ChildPicker` | `Agl:ChildPicker` | The main command of a file with no main tool: lists its child commands and runs the one picked |
| `Dyl:DocsTile` | `Agl:DocsTile` | The Open Docs button of a DCL dialog, opening a page of the module |
| `Dyl:SuiteFileOn-p` | `Agl:SuiteFileOn-p` | Whether an Apps file is turned on in the Startup Suite |
| `Dyl:SuiteFileOn` | `Agl:SuiteFileOn` | Turns an Apps file on |
| `Dyl:SuiteFileLoad` | `Agl:SuiteFileLoad` | Loads an Apps file turned on, and the library modules it needs |
| `Dyl:Lang` | `Agl:Lang` | The language of AggioCad (Environment of the Settings) |
| `Dyl:LangAcad` | `Agl:LangAcad` | The language of the AutoCAD installed |
| `Dyl:ReactorsOn-p` | `Agl:ReactorsOn-p` | Whether the reactors are on (the master switch of the Settings) |
| `Dyl:ReactorsAdd` | `Agl:ReactorsAdd` | Registers the stop function of a Lisp reactor of a module (MyTools) |
| `Dyl:ReactorsStop` | `Agl:ReactorsStop` | Stops every Lisp reactor of the modules |
| `Remote>>Dyl:LayerKeyCheck` | `Agl:LayerKeyCheck` | Checks a layer against its layer key, asks to update it (the answer remembered in the Settings) |
| `Remote>>Dyl:LayerKeyExpected` | `Agl:LayerKeyExpected` | What a layer of a key is expected to be in a phase |
| `Remote>>Dyl:PhaseList` | `Agl:PhaseList` | The phases (code, description) in the language of the AutoCAD installed |
| `Remote>>Dyl:PhaseOf` | `Agl:PhaseOf` | The phase code of a layer name |
| `Remote>>Dyl:PrefGet` | `Agl:PrefGet` | A file preference (class, units, language) |
| `Remote>>Dyl:PrefDictionary` | `Agl:PrefDictionary` | The main dictionary of a language |

*Why: these are what the programs kept in the modules use today (found by `Boundary.py`), plus what the conventions already tell a module to use (the user files, the Startup Suite, the reactors of MyTools); a list that only grows by a change of this file keeps the host free to change the rest. `Agl:` names the API of the host apart from the functions of the DynALisp module, which keep `Dyl:` (Samuel, 2026-12-08: the commands of the host become `Agl-*`).*

## The Manifest

- Each module has a manifest, `Modules\<Module>\Module.csv`, one `Key;Value` line each: `Name` (the folder), `Title` (shown to the user), `Prefix` (of its commands: `Dyl`, `LM`), `MinHost` (the version of the host API it needs), `Library` (1: loaded on demand, gileCAD), `Ribbon` (its CUIx), `Diagnostics` (the function of its section of `Dyl-Diagnostics`), `PrepSteps` (its steps of the output prep), when it has them.
- The host reads the manifests of every module folder for their paths, their library state and their hooks, and calls a hook caught (`vl-catch-all-apply`) and timed as a startup step (`Dyl:StartupStep`).

*Why: what the host knows of a module comes from one file of the module, so a module is added or removed with its folder alone, and the host names none of them.*

## Ribbons

- Each module that has commands on the ribbon has **its own tab**, a partial CUIx in its folder (`Modules\Dynalisp\DynALisp.cuix`, tab DynALisp, menu group `DYNALISP`), made by `Installer\Ribbon\BuildRibbon.py` from the `Ribbon.csv` and `Ribbon.<code>.csv` of the module (`Modules\Dynalisp\Ribbon`). The host has its own (`AggioCad.cuix`, tab AggioCad). Each CUIx is listed in `PackageContents.xml`; a module of the user (MyTools) is loaded once with `CUILOAD` by the host.
- A live drop-down (the Level, From and To of Layer Transfer) is declared by a row of the `Ribbon.csv` of its module (the functions that give its values, its value and set it) and added by the ribbon plugin of the host, which knows nothing of the tool.

*Why: a partial CUIx is what AutoCAD keeps in its workspaces, its CUI editor and its quick access toolbar, never lost when AutoCAD makes the ribbon again, which a tab made in .NET is; and a module with its own tab is seen, and turned off, apart from the product.*

## Steps Of The Split

The seven steps go on one branch, `feature/aggiocad-host-split`, one pull request, tried in AutoCAD once when they are all done (see Batches in [Git](../CONVENTIONS.md#git)); `main` is merged into it as it goes. Each step is one commit or a few, a file moved in a commit of its own; `Boundary.txt` shrinks with each one, and is empty at the end.

| Step | What it does |
|---|---|
| 1 | This file, `Boundary.py` and the list of the crossings found |
| 2 | The API published under `Agl:`; the host gets its own copy of the functions of Lee Mac it uses (`Remote\Dyl-Basics.lsp` stays the module's); the modules call the API |
| 3 | `Module.csv` of each module; the host reads from it the paths, the libraries and the hooks |
| 4 | The files of `HOST_IN_MODULE` move to `Contents\Resources`, with their data, windows and docs, the user's copies carried to their new paths; then the inner functions of the host renamed `Agl:` |
| 5 | The docs website on two levels: AggioCad, then its modules |
| 6 | The tabs AggioCad and DynALisp, the drop-downs declared by the module |
| 7 | The commands of the host named `Agl-*` (`Agl-Gallery`, `Agl-Manager`, `Agl-Settings`...) |

*Why: Samuel chose one branch for the whole split (2026-12-10): one test in AutoCAD instead of five, and `main` never holds a host half separated.*

## Names Of The Host

The host names its code `Agl` (`Agl:` functions, `Agl-*` commands); the DynALisp module keeps `Dyl`. The names are changed in three times:

1. **The API** (step 2): each function of the table is defined under its `Agl:` name, and its former name stays an alias of it while the code of the host still calls it; the modules call only the `Agl:` names.
2. **The inner functions of the host** (step 4, after the files have moved): `Dyl:`, `Remote>>Dyl:` and `MAJ:` functions of the host renamed `Agl:`, a few files per commit, never in the commit that moves them; the aliases of step 1 go once nothing calls them.
3. **What the user's data or AutoCAD holds** (after the split, each with its own migration and test): the `Dynalisp*` settings, `dynalisp.mnl`, the `DynALisp.*.dll` plugins, the menu group `DYNALISP` and the UIDs `RBN_DYL_*` of the host ribbon, the saved settings and the profile; a new name keeps reading its former one (see [AggioCad And DynALisp](../CONVENTIONS.md#aggiocad-and-dynalisp)).

*Why: a name only the code knows is changed with a search and the witness tests; a name kept in the user's settings, files or workspace is lost to them if changed without carrying it over, so each gets its own change (Samuel, 2026-12-10).*
