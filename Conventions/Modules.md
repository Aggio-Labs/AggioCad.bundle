# Modules

The Modules conventions of AggioCad, part of the [AggioCad
Conventions](../CONVENTIONS.md): read before changing what the AggioCad host
gives a module, what a module asks of the host, or before moving a file between
them. When a new convention of this topic is agreed, add it here, with the
reason for it.

## Host And Modules

- **AggioCad is the host**: it loads the modules and gives them what they share
  (the Startup Suite, the Settings, the user files, the windows, the docs, the
  updates, the .NET core), and it holds the tools that are part of the product:
  Quick Draw and the preset tools (Quick Shape, the materials, the hatch
  presets, the Manager, the Gallery), the simulation, the drawing standards
  (layer keys, object layer keys, phases, draw order), the output (Command
  Optimizer, Prep Drawing), the revisions, the environment (system variables,
  file preferences, units, grid) and `Agl-Diagnostics`.
- **A module is a folder of `Contents\Modules`** that the host loads:
  **DynALisp** (`Modules\Dynalisp`), the small Lisp programs a user reads and
  changes; **LeeMac**, the sample module; **gileCAD**, a library; **MyTools**,
  the user's own (never committed).
- A part goes to **DynALisp** only when it meets the four conditions below;
  otherwise it is part of the host:
    1. It is Lisp only, with no plugin or .NET code of its own.
    2. Nothing else depends on it: neither the host nor an App outside its own
       file.
    3. It has no startup step, no setting of the Settings window, no reactor and
       no tab of the Manager.
    4. A user can change it and load it again (`Agl-Reload`) without building
       anything.

    A window of its own (a `.xaml` of its `Res`) is allowed: it is shown through
    the host API.

- **The host is laid out as a module** whose folder is `Contents\Resources` (its
  entry `AggioCad`, first of `*agl:modules*`): its tools in `Apps`, its shared
  code in `Remote`, its data files and windows in `Res` (`*agl:res`), its pages
  in `Docs` and `DevDocs` (step 5 of the split). The Startup Suite names its
  Apps files `AggioCad\Apps\<Group>\<File>.lsp`, and the code reaches the folder
  of any of them through `Agl:ModuleRoot`, `Agl:ModPath` and `Agl:ModRel`, never
  through a path of its own. `HOST_IN_MODULE` of `Installer\Check\Boundary.py`,
  the files of the host left in the folder of a module, is empty since step 4
  and stays so.

*Why: Samuel keeps DynALisp for the small Lisp programs that are easy to change,
apart from the product (2026-12-03); the tools that moved to .NET, or that other
parts use, belong with the core they depend on (decided by Samuel, 2026-12-03:
Quick Draw, the materials, the Manager and the simulation go to the host).*

## The Boundary

- **The host never names a module**: no function, file, folder or path variable
  of a module (`*dyl:dyl`, `*dyl:dylres`, `*dyl:apps`, `*dyl:lmapps`,
  `*agl:custom`) in its Lisp, no path of the Startup Suite that starts with a
  module (`"Dynalisp\\Apps\\..."`: a file of the host is
  `"AggioCad\\Apps\\..."`), no module folder in its plugins
  (`"Modules", "Dynalisp"`), no command of a module on its ribbon. What a module
  brings (its paths, its ribbon, its section of `Agl-Diagnostics`, its steps of
  the output prep) it declares in its manifest, and the host calls it from
  there.
- **A module calls only the host API** (the table below), never another function
  of the host (`Agl:SuiteBuild`, a `Remote>>Agl:` function of a host tool...).
  What it needs that the API does not give, it keeps a copy of (a short list
  function), or the API gets it, in a change of this file.
- A module never calls another module, except a library module (LeeMac, gileCAD)
  loaded on demand by the host; the Dynalisp module never does (see
  [Folders](../CONVENTIONS.md#folders)).
- **`Installer\Check\Boundary.py` finds every crossing** (a host call into a
  module, a module call outside the API, a module path named by the host, a
  module command on the host ribbon), compared with the list of those known,
  `Installer\Check\Boundary.txt`. A user copy saved before its default moved
  from a module to the host is still read at its former folder where that folder
  is declared (`*agl:moved*`, `Bundle.Moved`, `Host.UserFile`, the `FORMER` of
  `Boundary.py`): not a crossing, the host reads its own file where it used to
  be. Run it before each commit that touches the host or a module: a new
  crossing is refused (fixed before the commit), and a crossing taken away is
  taken out of the list in the same commit (`--write`).

*Why: the host and a module that reach into each other cannot be changed apart:
a function renamed in one breaks the other, and a module cannot be added,
removed or shared on its own. A call through one written list keeps the passage
between them single and seen, and a script that refuses a new crossing keeps the
boundary from coming back after the split.*

## Host API

What the host gives a module, under the prefix `Agl:`. A module calls only the
names of the first column; the former name (the second column) stays an alias,
for a module of the user written before AggioCad (`MyTools`), until the
migrations of the user's data (see [Names Of The Host](#names-of-the-host)); a
module of AggioCad that calls it is refused by `Boundary.py`.

| Function | Former name | What it gives |
| --- | --- | --- |
| `Agl:UserFile` | `Dyl:UserFile` | The file to read: the user's copy of a data file of the module, else its default (see [User Files](../CONVENTIONS.md#user-files)) |
| `Agl:UserFileW` | `Dyl:UserFileW` | The file to write: the user's copy, its folders made |
| `Agl:UserPath` | `Dyl:UserPath` | The path of the user's copy of a file under `Contents` |
| `Agl:UserDir` | `Dyl:UserDir` | The folder to read: the user's copy of a folder of the module, else its default |
| `Agl:UserDirW` | `Dyl:UserDirW` | The folder to write: the user's copy, made from the default the first time |
| `Agl:CsvRead` | `Remote>>Dyl:CsvRead` | The rows of a CSV file, read once per session by the .NET core |
| `Agl:CsvHead` | `Remote>>Dyl:CsvHead` | The names of the header of a CSV file |
| `Agl:CsvWrite` | `Remote>>Dyl:CsvWrite` | Writes the rows of a CSV file and tells the .NET core |
| `Agl:WinShow` | `Dyl:WinShow` | Shows a window (a `.xaml` of the `Res` of the module) with its values, returns the button and the values |
| `Agl:WinGet` | `Dyl:WinGet` | A value of the window returned |
| `Agl:WinIdx` | `Dyl:WinIdx` | The index picked in a list of the window returned |
| `Agl:WinOn-p` | `Dyl:WinOn-p` | Whether a check box of the window returned is checked |
| `Agl:WinList` | `Dyl:WinList` | The values of a list to show, and the index picked |
| `Agl:WinTog` | `Dyl:WinTog` | The value of a check box to show |
| `Agl:WinOff` | `Dyl:WinOff` | The values that grey out controls of the window shown |
| `Agl:Ask` | `Dyl:Ask` | Asks a question in a window of AggioCad, returns T for its Yes button |
| `Agl:ChildPicker` | `Dyl:ChildPicker` | The main command of a file with no main tool: lists its child commands and runs the one picked |
| `Agl:DocsTile` | `Dyl:DocsTile` | The Open Docs button of a DCL dialog, opening a page of the module |
| `Agl:SuiteFileOn-p` | `Dyl:SuiteFileOn-p` | Whether an Apps file is turned on in the Startup Suite |
| `Agl:SuiteFileOn` | `Dyl:SuiteFileOn` | Turns an Apps file on |
| `Agl:SuiteFileLoad` | `Dyl:SuiteFileLoad` | Loads an Apps file turned on, and the library modules it needs |
| `Agl:Lang` | `Dyl:Lang` | The language of AggioCad (Environment of the Settings) |
| `Agl:LangAcad` | `Dyl:LangAcad` | The language of the AutoCAD installed |
| `Agl:ReactorsOn-p` | `Dyl:ReactorsOn-p` | Whether the reactors are on (the master switch of the Settings) |
| `Agl:ReactorsAdd` | `Dyl:ReactorsAdd` | Registers the stop function of a Lisp reactor of a module (MyTools) |
| `Agl:ReactorsStop` | `Dyl:ReactorsStop` | Stops every Lisp reactor of the modules |
| `Agl:LayerKeyCheck` | `Remote>>Dyl:LayerKeyCheck` | Checks a layer against its layer key, asks to update it (the answer remembered in the Settings) |
| `Agl:LayerKeyExpected` | `Remote>>Dyl:LayerKeyExpected` | What a layer of a key is expected to be in a phase |
| `Agl:PhaseList` | `Remote>>Dyl:PhaseList` | The phases (code, description) in the language of the AutoCAD installed |
| `Agl:PhaseOf` | `Remote>>Dyl:PhaseOf` | The phase code of a layer name |
| `Agl:PrefGet` | `Remote>>Dyl:PrefGet` | A file preference (class, units, language) |
| `Agl:PrefDictionary` | `Remote>>Dyl:PrefDictionary` | The main dictionary of a language |
| `Agl:ModuleRoot` | | The folder of a module (its name: `"Dynalisp"`), for its own `Res` and `Docs`; `Contents\Resources` for `AggioCad`, the host |
| `Agl:ResDir` | | The folder of the data files of the host (`Resources\Res`: the dictionaries, `AEC\Standard`...), read through `Agl:UserFile` |

*Why: these are what the programs kept in the modules use today (found by
`Boundary.py`), plus what the conventions already tell a module to use (the user
files, the Startup Suite, the reactors of MyTools); a list that only grows by a
change of this file keeps the host free to change the rest. `Agl:` names the API
of the host apart from the functions of the DynALisp module, which keep `Dyl:`
(Samuel, 2026-12-08: the commands of the host become `Agl-*`).*

## Files Moved Between Them

- A default moved from a module to the host, or back, keeps the **user's copy
  made before** it moved: `*agl:moved*` of `AggioCad.mnl` lists each former
  folder and its new one (`\Resources\Res\` and `\Modules\Dynalisp\Res\`).
  `Agl:UserFile` and `Agl:UserDir` read the former copy while there is no new
  one, `Agl:UserFileW` and `Agl:UserDirW` write the new one (a folder copied
  from the former one the first time), and `Agl-UserFiles` shows the former copy
  only while it is the one read. The .NET core does the same (`Bundle.Moved`,
  `UserFormer`), and so does the ribbon plugin.
- A setting that holds a path of the bundle (the custom dictionary of the File
  Preferences, the plot styles folder) is carried to the new path by the code
  that sets it, recognising the former one (`Agl:FormerDefault`).
- The witness files written by the Lisp
  (`Installer\Core\Tests\Witness\Lisp\<case>\User`) follow: what the code writes
  is at the new path, what it read at the former one stays there.

*Why: the `User` folder holds the edits of each user, out of git; a file of the
host moved out of the module must not lose them, and a user copy is never moved
by the code, so going back to an older branch still finds it.*

## The Manifest

- Each module has a manifest, `Modules\<Module>\Module.csv`: a `Key;Value`
  header, then one `Key;Value` line each:
    - `Name`: the folder; `Title`: shown to the user (`DynALisp`,
      `LeeMac sample`); `Prefix`: of its commands (`Dyl`, `LM`, `GC`).
    - `MinHost`: the version of the host API it needs (`*agl:api*` of
      `AggioCad.mnl`, raised when a function of the API changes or goes); a
      module that asks for a later one is not loaded, said at startup and by
      `Agl-Diagnostics`.
    - `Library`: 1 when its Remote holds only subfunctions for the Apps of the
      other modules, loaded on demand (LeeMac, gileCAD: `*agl:libmods*`).
    - `UsesLibraries`: 0 when its Apps never need the library modules
      (Dynalisp); 1 by default.
    - `DocsCommand`: the command that opens the docs index of the module
      (`LM-Docs`), defined by the host and listed in `Agl-Info`.
    - `Ribbon`: its CUIx, in its folder (`DynALispModule.cuix`, see
      [Ribbons](#ribbons)).
    - `Diagnostics` (the function of its section of `Agl-Diagnostics`) and
      `PrepSteps` (its steps of the output prep), once a module has them.
- The host reads the manifests at each startup (`Agl:ModulesRead`,
  `Agl:ModuleGet`, `Agl:ModuleOn-p`) and takes from them what it knows of a
  module, never from its name. A folder without one (`MyTools`) is loaded with
  the defaults: its Remote at startup, its Apps given the library modules. A
  hook (`Diagnostics`, `PrepSteps`) is called caught (`vl-catch-all-apply`) and
  timed as a startup step (`Agl:StartupStep`).

*Why: what the host knows of a module comes from one file of the module, so a
module is added or removed with its folder alone, and the host names none of
them.*

## Ribbons

- Each module that has commands on the ribbon has **its own tab**, a partial
  CUIx in its folder, named by the `Ribbon` line of its manifest
  (`Modules\Dynalisp\DynALispModule.cuix`, tab DynALisp, the `Title` of the
  manifest), made by `Installer\Ribbon\BuildRibbon.py` from the `Ribbon.csv` and
  `Ribbon.<code>.csv` of the module (`Modules\Dynalisp\Ribbon`), with its texts
  in another language beside it (`DynALispModule.Ribbon.fr.csv`). Its menu group
  is the name of its CUIx in capitals (`DYNALISPMODULE`), its UIDs
  `RBN_<menu group>_*`; the ribbon plugin and `Agl-Diagnostics` find it from the
  manifest. Its tab holds only the commands of its module (`Boundary.py`).
- The CUIx of a module is never named as an MNL file: AutoCAD loads `<name>.mnl`
  with a CUIx of that name, in its folder or the support path (a `AggioCad.cuix`
  in the module would load `AggioCad.mnl` of the host a second time).
- The host keeps its tab in `Contents\Resources\AggioCad.cuix` (tab AggioCad,
  menu group `DYNALISP`, UIDs `RBN_DYL_*`): its file name loads `AggioCad.mnl`
  (both named `dynalisp` until 2026-12-10, renamed together, Samuel), and its
  menu group and UIDs are what the workspaces and the quick access toolbar of
  AutoCAD keep of it, so they stay, renamed with the user's data (see [Names Of
  The Host](#names-of-the-host)). The file names are not kept anywhere:
  `PackageContents.xml` loads the CUIx for the session, and the setup removes
  `Contents\Resources` before copying the new one, so no former `dynalisp.mnl`
  is left to load.
- Each CUIx is listed in `PackageContents.xml`, loaded for the session, never
  with `CUILOAD` (which writes it in the main CUIx of the user).
- A tab of a module has buttons only: a live drop-down (the Auto-phase and Phase
  of Layer Phase, the Level, From and To of Layer Transfer) is made by the
  ribbon plugin of the host, so a tool that needs one is a tool of the host
  (Layer Transfer moved to the host for it, 2026-12-10).

*Why: a partial CUIx is what AutoCAD keeps in its workspaces, its CUI editor and
its quick access toolbar, never lost when AutoCAD makes the ribbon again, which
a tab made in .NET is; and a module with its own tab is seen, and turned off,
apart from the product. A drop-down of the plugin that knew the rules of a
module would tie a build of the host to it, while a tab of buttons is made from
the files of the module alone.*

## Steps Of The Split

The seven steps go on one branch, `feature/aggiocad-host-split`, one pull
request, tried in AutoCAD once when they are all done (see Batches in
[Git](../CONVENTIONS.md#git)); `main` is merged into it as it goes. Each step is
one commit or a few, a file moved in a commit of its own; `Boundary.txt` shrinks
with each one, and is empty at the end.

| Step | What it does |
| --- | --- |
| 1 | This file, `Boundary.py` and the list of the crossings found |
| 2 | The API published under `Agl:`; the host gets its own copy of the functions of Lee Mac it uses (`Remote\Dyl-Basics.lsp` stays the module's); the modules call the API |
| 3 | `Module.csv` of each module; the host reads from it the paths, the libraries and the hooks |
| 4 | The files of `HOST_IN_MODULE` move to `Contents\Resources`, with their data, windows and docs, the user's copies carried to their new paths; then the inner functions of the host renamed `Agl:` |
| 5 | The docs website on two levels: AggioCad, then its modules |
| 6 | The tabs AggioCad and DynALisp, the drop-downs declared by the module |
| 7 | The commands of the host named `Agl-*` (`Agl-Gallery`, `Agl-Manager`, `Agl-Settings`...) |

*Why: Samuel chose one branch for the whole split (2026-12-10): one test in
AutoCAD instead of five, and `main` never holds a host half separated.*

## Names Of The Host

The host names its code `Agl` (`Agl:` functions, `Agl-*` commands); the DynALisp
module keeps `Dyl`. The names are changed in four times:

1. **The API** (step 2): each function of the table is defined under its `Agl:`
   name, and its former name stays an alias of it while the code of the host
   still calls it; the modules call only the `Agl:` names.
2. **The inner functions of the host** (step 4, after the files have moved):
   `Dyl:`, `Remote>>Dyl:` and `MAJ:` functions of the host renamed `Agl:`, a few
   files per commit, never in the commit that moves them: those of
   `AggioCad.mnl`, of `Remote`, of `Apps`, then the Lisp functions of the .NET
   plugins (`LispFunction`). Nothing of AggioCad calls the former names any
   more; the aliases of step 1 stay for a module of the user (`MyTools`, its
   Reactor files call `Dyl:ReactorsAdd`), each with its comment, and go with the
   migrations of step 3. The variables of the host followed (2026-12-11):
   `*dyl:` and `MAJ:` are `*agl:` (`*agl:prepsteps*`...), its path variables
   keeping their `*dyl:` name as an alias for a module of the user.
3. **The commands and files of the host** (step 7): its commands, Apps, Remote
   and Res files, docs pages and pictures `Dyl-*` renamed `Agl-*` (Quick Draw
   Gallery is `Agl-Gallery`, `Dyl-reload` and `Dyl-RESTORECOMMANDS` spelled
   `Agl-Reload` and `Agl-RestoreCommands`), the files in a commit of their own
   (`git mv`), then the lines that name them; the former names of the commands
   are not kept (see [Commands](../CONVENTIONS.md#commands)). What the user kept
   under them is carried over where it is read: an alias of a user copy of
   `Aliases.csv` by `*agl:cmdrenamed*` (and `Aliases.Renamed` of the core), the
   Load values of a user copy of `StartupSuite.csv` by `*agl:filerenamed*`
   (`Agl:SuiteBuild`), the place of a window by its former name (`Places` of
   `Bridge.cs`), and a window of the host asked by a module of the user under
   its former name (`Dyl-Ask.xaml`) is found under its new one (`Agl:WinFile`).
4. **What the user's data or AutoCAD holds** (after the split, each with its own
   migration and test; 2026-12-11): the .NET plugins, the looks, the saved
   settings, the profile, the folder beside a project, the data of the objects
   and drawings, the plot styles; a new name keeps reading its former one (see
   [AggioCad And DynALisp](../CONVENTIONS.md#aggiocad-and-dynalisp)). The
   `Dynalisp*` settings and the menu group `DYNALISP` of the host and its UIDs
   `RBN_DYL_*` keep their names.

*Why: a name only the code knows is changed with a search and the witness tests;
a name kept in the user's settings, files or workspace is lost to them if
changed without carrying it over, so each gets its own change (Samuel,
2026-12-10).*
