# AggioCad Conventions

The rules every program, window and data file of AggioCad follows. This file is
the core, read for every change: the rules of the smaller topics in full, and
for each larger topic its main rules and the file of `Conventions` that holds
all of them, to read before changing what it covers. When a new convention is
agreed, add it here or to the file of its topic, in its section, with the reason
for it.

*Why: this file is read for every change, so it holds only what every change
must know; the rules of a topic are read when work on it starts, and a session
carries only the rules of its work.*

| Topic | Read before changing |
| --- | --- |
| [Modules](Modules.md) | What the host gives a module or a module asks of the host, or a file moved between them |
| [Presets And Materials](PresetsAndMaterials.md) | Quick Draw, Quick Shape, the assemblies, the materials, the hatch presets, the groups, the previews of a hatch or the AggioCad data of an object |
| [Catalogs](Catalogs.md) | The tool catalogs, their palettes, tools, components and sizes, or what shows them |
| [Simulation](Simulation.md) | The simulation, its zones, its climates or what it shows |
| [Project Files](ProjectFiles.md) | Data kept with a project (the revisions) |
| [Versions And Updates](VersionsAndUpdates.md) | The version, a release, the setup or the uninstall, or a .NET plugin |
| [Ribbon](Ribbon.md) | The ribbon, its icons, its translations, its plugin or a right-click menu |
| [Windows](Windows.md) | A window (WPF or DCL), its picture in the docs or the Manager |
| [Docs](Docs.md) | A docs page, the docs website or their translation |
| [Claude](Claude.md) | The extension of the Assistant or anything that asks Claude |
| [Spell Dictionaries](SpellDictionaries.md) | A spell dictionary |

## AggioCad And DynALisp

- The product is **AggioCad**, by Aggio Labs (repositories
  `Aggio-Labs/AggioCad.bundle`, `AggioCad`, `AggioCad.docs`; installed as
  `AggioCad.bundle`). It is the frame: `Contents\Resources` (the ribbon,
  `AggioCad.mnl`, the Startup Suite, the .NET plugins), the Settings, the
  Manager, the updates. Its tools come in modules; **DynALisp** is the module
  `Modules\Dynalisp`, beside LeeMac and gileCAD.
- What the user sees names the product AggioCad: the ribbon tab and its core
  panel, the window titles (`AggioCad - <window>`), the messages of the core,
  the setup, the releases, the docs website. A tool of the DynALisp module keeps
  its name and its commands (`Dyl-*`, `Pst-*`, their aliases); the commands of
  the host are `Agl-*` (`Agl-Settings`, `Agl-Gallery`, `Agl-Manager`).
- The docs, the READMEs, What's New (its released versions too; What's New for
  Developers keeps the titles of its pull requests as they were) and these
  conventions name the product AggioCad, never DynALisp, and never tell of a
  former name: DynALisp names only the module or a technical name (a former name
  still read, a namespace, a setting, a folder).
- The names inside the code are AggioCad, each renamed with what it needs to
  carry over (the former name still read): `AggioCad.mnl` and `AggioCad.cuix`
  (2026-12-10), the beacon file `AGLB.txt` (`DYLB.txt` before), the messages,
  reports and temporary files of the host; then (2026-12-11) the .NET plugins
  `AggioCad.*.dll` and their namespaces `AggioCad.*` (a window of a module of
  the user that names `clr-namespace:DynALisp.Windows` is read as
  `AggioCad.Windows`), the default look `AggioCad Dark`, the saved settings
  `AggioCad Settings <date>` (`AggioCad-Settings.txt`), the profile `AggioCad`,
  the folder `AggioCad` beside a project, the extended data `AGGIOCAD` and the
  dictionary `agl-layer` of a drawing, the plot styles `Agl *.ctb` and the
  templates `Agl *.dwt`, the variables of the host `*agl:*` (its path variables
  keep their `*dyl:` name as an alias) and the prefix `agl:` of the windows.
  Kept, since AutoCAD or the user's data hold them: the `Dynalisp*` settings,
  the menu group `DYNALISP` and the UIDs `RBN_DYL_*` of the ribbon. A line of
  the core that other code reads keeps reading its former name too
  (`DynALisp loaded` in the clean startup, the title `DynALisp` of the tab).
- The functions of the host are named `Agl:` (`Agl:UserFile`,
  `Remote>>Agl:PhaseSet`, the Lisp functions of its .NET plugins); the DynALisp
  module keeps `Dyl:`. The former names of the host API stay aliases for a
  module of the user written before AggioCad (see [Names Of The
  Host](Modules.md#names-of-the-host)).
- The branch `release/1.x` (AutoCAD 2015 to 2024) holds version 1.x, its names
  unchanged.

*Why: DynALisp was never released, so no user knew the product by that name, and
a note on a rename would only confuse them (Samuel, 2026-12-09). AggioCad holds
more modules than DynALisp, so the user sees the name of the product and the
module keeps its own; naming only what the user sees first keeps every command,
setting and file of a user working, and lets each internal name be renamed with
its own migration and test.*

## Host And Modules

- AggioCad is the **host**; DynALisp, LeeMac, gileCAD and MyTools are
  **modules** it loads. DynALisp keeps only the small Lisp programs a user can
  change without building anything; the tools that moved to .NET or that other
  parts use (Quick Draw and the preset tools, the simulation, the drawing
  standards, the output, the environment, `Agl-Diagnostics`) are part of the
  host.
- The host never names a function, file or folder of a module, and a module
  calls only the **host API** (the table of
  [Conventions/Modules.md](Modules.md)). `python
  Installer\Check\Boundary.py` finds every crossing: run it before each commit
  that touches the host or a module; a new crossing is refused, one taken away
  leaves `Installer\Check\Boundary.txt` in the same commit (`--write`).

The rest: [Conventions/Modules.md](Modules.md), read before changing
what the host gives a module or a module asks of the host, or before moving a
file between them.

## Folders

Each module is a folder of `Contents\Modules\<Module>` (Dynalisp, LeeMac...),
with these sub-folders:

- **Apps** - the commands of each tool, one Lisp file per tool, in a group
  folder (`Apps\Draw`, `Apps\Layer`...). Indexed by the Startup Suite
  (`Agl-Suite`): turned on or off, with aliases and a docs page.
    - A file that uses the functions of an Apps file (Pick hatch of the Hatch
      Presets window, `rpat:rebuild-hatch` of `Agl-RebuildPat.lsp`) checks it is
      turned on (`Agl:SuiteFileOn-p`), asks to turn it on when it is off and
      turns it on (`Agl:SuiteFileOn`), then loads it (`Agl:SuiteFileLoad`) when
      its function is not defined yet. Never load an App that is turned off
      without asking.
- **Remote** - code loaded at startup for every App: shared functions
  (`Remote>>` prefix), module paths, the readers and setters of the settings
  (e.g. `Remote>>Agl:DrawOrderAutoSet`). Remote files load in alphabetical
  order: a file of the Dynalisp module that loads before `Dyl-Paths.lsp` reaches
  its folder with `(Agl:ModuleRoot "Dynalisp")` instead of `*dyl:dyl`; the host
  reaches its own with `*agl:res`, set by `AggioCad.mnl` before any Remote
  loads.
    - The Remote folders of the **library modules** (`*agl:libmods*`: LeeMac,
      gileCAD, over 11,000 lines of subfunctions) are **loaded on demand**,
      never at startup: once in a drawing (`Agl:LibsLoad`), just before the
      first App of a module other than Dynalisp loads (its commands are stubs
      that load them, `Agl:LibAutoload`; `Agl:SuiteFileLoad` loads them too).
      The Remote of Dynalisp and of `MyTools` still load at startup.
    - The Dynalisp module never needs a library module: a function of theirs
      that it uses is copied, unchanged and credited, into
      `Remote\Dyl-Basics.lsp` (`Remote>>LM:str->lst`, `Remote>>LM:csv->lst`...),
      and changed in both files together. Its Apps and Remote call only that
      copy, or a function of their own. The host keeps a copy of its own of
      those it uses, under the prefix `Agl:LM:`
      (`Contents\Resources\Remote\Agl-Basics.lsp`), changed with the other two:
      it never calls the copy of the module.
- **Reactor** - the Lisp reactors of a module of the user (`Reactor>>` prefix),
  loaded after Remote only while the AggioCad reactors are on; the Dynalisp
  module has none, its reactors are in C# (see [Reactors](#reactors)).
- **Res** - the data files (CSV) and windows of the module. Reached with
  `*dyl:dylres` in the Dynalisp module, `(Agl:ModuleRoot "<Module>")` from the
  host.
- **Docs** - the **User Guide** of the module: one page per Apps file, in the
  same group folder (`Docs\Draw\Agl-QuickDraw.htm`), plus `index.htm`, its
  pictures in an `images` folder beside the pages.
- **DevDocs** - the **Developer docs** of the module: the same group folders and
  page names (`DevDocs\Draw\Agl-QuickDraw.htm`), plus `index.htm`.
    - Both are published on the docs website (see [Docs](Docs.md))
      and neither is installed by the setup: only a git clone has them.
    - The index of the host (`Contents\Resources\Docs\index.htm`) has two
      sections. **AggioCad** holds what every module shares, which is not a
      tool: `Core` (the windows of the core), `Plugins` (the ribbon, the .NET
      plugins) and `Conventions` (the standards the programs follow,
      `LayerNaming.htm`). **Tools** holds the tools of the host, one sub-heading
      per group folder. The index of a module (the Dynalisp module) has its
      **Apps** only, one sub-heading per group folder, and links to the index of
      the host.
    - A page that is not an App goes in the docs of the host, in the folder
      named after its sub-heading of the AggioCad section, never in a group
      folder of Apps. A new part of the core (a plugin, a standard) gets its
      page there and its row in that sub-heading. A sub-window of an App (the
      Band Settings of Quick Draw) is part of that program: its page goes beside
      the page of the App, in its group folder, named after its window file
      (`Docs\Draw\Agl-QuickDrawBandSettings.htm` for
      `Res\Agl-QuickDrawBandSettings.xaml`), and the page of the App shows it
      under *Its Windows* (see [Docs](Docs.md)). The index of the
      module lists it too, in the rows just under its App
      (`<tr class="window">`, indented, *Window of Quick Draw* in place of its
      syntax), in the User Guide as in the Developer docs, so every page can be
      reached from the index.

`Contents\Resources` is the **host**, laid out as a module: `AggioCad.mnl`, the
Startup Suite (`StartupSuite.csv`, `Aliases.csv`), the ribbon (`AggioCad.cuix`,
`AggioCad.Ribbon.dll`), the .NET plugins and `docs.css`, then the same
sub-folders as a module: `Apps` (the tools of the host, rows of the Startup
Suite under the module `AggioCad`, path `AggioCad\Apps\...`), `Remote`, `Res`
(its data files and windows, `*agl:res`; the templates, the plot styles, the
dictionaries) and, from step 5 of the split, `Docs` and `DevDocs`. A file that
belongs to a module never goes there, and the folder of a module never holds a
file of the host.

The **logo and banner of AggioCad**
(`Contents\Resources\Icons\aggiocad-logo.svg`, `aggiocad-banner.svg`, each with
its `-dark` copy for a dark background and the banner with its `.fr` copy) are
copies of the brand kit of Aggio Labs (`Aggio-Labs/.github`,
`assets/brand/produits`, drawn by its `build.py`), never edited here: a change
is made in the kit and copied again. They head the README and the docs website
(the banner on its home, the logo in its header), the `-dark` copy shown in dark
mode. The **logo of the DynALisp module** (`dynalisp-logo.svg`, `-white`,
`-mono`) is drawn by `Installer\Logo\BuildLogo.py`, never edited by hand: its
orange and teal are the colours of AggioCad, in the docs website and the ribbon
icons as well.

*Why: every product of Aggio Labs (AggioCad, the Assistant, the plugin for
Revit) takes its logo and banner from the same kit, drawn by one program, so
they stay alike; a copy edited here would drift from it.*

The **LeeMac** module is the **sample module**: in its docs index, its pages,
the README and the core windows it is described as a sample that showcases what
AggioCad does with existing AutoLISP programs (indexed in the Startup Suite,
main and child commands, aliases, shared subfunctions, a docs page per program),
and the model for a module of one's own. Its programs keep their author and
licence.

*Why: a module stays self-contained, and the core holds only what runs every
module. A drawing that runs only the tools of Dynalisp never reads the libraries
of the other modules, so it opens faster. The user decides which Apps are turned
on, and an App turned on is only autoloaded: its functions are defined once one
of its commands has run. The LeeMac module shows, with real programs, how any
collection of AutoLISP code becomes a DynALisp module. In the docs, what runs
every module is kept apart from the Apps, so a page found in a group folder is
always the page of a program or of one of its windows, and a window is found
under its program.*

## Commands

- Each Lisp file has **one main command**, named after what it does: `Agl-*` in
  the host, `Dyl-*` in the Dynalisp module, `LM-*` in the LeeMac sample module.
- Its other commands (presets, variants) are **child commands named `Pst-*`**,
  run by their aliases. When a file has no natural main tool, its main command
  is a picker (`Agl:ChildPicker` in `AggioCad.mnl`) that lists its children.
- Short names are **aliases** in `Resources\Aliases.csv`, never extra code (the
  original names of a program, e.g. Lee Mac's `BATTE`, are short names). An
  alias is **never a long name with a command prefix** (`Agl-*`, `Dyl-*`,
  `LM-*`, `Pst-*`): Agl-Suite refuses it, and a former long name
  (`DYL-LAYFILTER`) is dropped, not kept as an alias. An alias never takes the
  name of a command of AutoCAD or of its Express Tools: a command always wins,
  so that alias is never defined. Agl-Suite refuses such a name and says what
  has it (`Agl:AliasTaken`), and an alias saved before its name was taken is
  reported with its command (*Alias TCOUNT of LM-TEXTCOUNT not defined: TCOUNT
  is already a command of another program...*). An original name that is taken
  gets another alias (`TXTCOUNT` for Lee Mac's `TCOUNT`).
- An alias (or a command) never takes the name of an **alias of `acad.pgp`**
  either (`DO` for `DONUT`, `CL` for `CENTERLINE`): Agl-Suite refuses it
  (`Agl:PgpAliases`), and Agl-Diagnostics reports a command turned on or an
  alias defined with such a name. An original name that is one gets another
  alias (`ACL` for Lee Mac's `CL`).
- To remove a program, remove with its file its rows of `StartupSuite.csv` (the
  default and its `User` copy), its aliases in `Aliases.csv` (both), its docs
  page and its rows and links in the other docs pages (the docs index of its
  module), and its ribbon row. A custom preset command (`Pst-QuickDrawCustom*`)
  is a dynamic child, not a row of `StartupSuite.csv`: its aliases are kept
  while the preset exists.
- The Apps file is **named exactly as its main command**, same spelling and case
  (`c:Agl-Materials` -> `Apps\Draw\Agl-Materials.lsp`), and so is its docs page
  (`Docs\Draw\Agl-Materials.htm`). A file that holds only functions, without a
  command (`LM-PrintList.lsp`), is named after what it holds.
- Command and file names are in **PascalCase**: each word starts with a capital
  and goes on in lower case, after the prefix (`Dyl-LayerExportToCsv`,
  `LM-ResetXrefLayers`), never all in capitals (`Dyl-EXPORTLAYERS`) or all in
  lower case (`dyl-list`). An AutoCAD term of one word is one word (`ByLayer`,
  `Linetype`, `Multileader`, `Xref`, `Mtext`); an acronym may keep its capitals
  (`LM-FormatDCL`, `Pst-QuickDrawCMU`). A name is spelled out, never abbreviated
  (`LM-ModelSpaceToPaperSpace`, not `LM-ms2ps`), and has no version number
  (`LM-DumpObject`, not `LM-DumpObjectV1-2`): the short names are aliases.
- To rename a command, update its rows of `StartupSuite.csv` before the Lisp
  file (so its Load value is kept); its short aliases follow it, and its former
  name is not kept. Rename its Apps file and its docs page with it, and update
  what names them: the `File` and `Path` columns of `StartupSuite.csv` (the
  default and its `User` copy), the `Agl:DocsTile` calls, and the links of the
  other docs pages.

*Why: typing "Agl" or "Dyl" in the AutoCAD command line suggests only the main
commands of the host or of the module (a `DYL-*` alias would add a second,
outdated name to that list). The child prefix must not contain "DYL" (the
suggestion list matches mid-string), and a leading `_` or symbol is parsed by
the command line, hence `Pst-`. A file named as its command is found from the
command (and the command from the file) without opening the Startup Suite.
PascalCase names read the same in the code, the docs and the AutoCAD command
line, which shows them in capitals anyway. An alias of `acad.pgp` is what every
AutoCAD user types: one of the two names would hide the other. An alias left
behind by a program removed points to nothing and is reported by Agl-Diagnostics
on every computer.*

### Calling AutoCAD Commands

- Lisp code calls an AutoCAD command by its **international name**: the command
  with `_.` in front (`"_.-layer"`, `"_.undo"`, `"_.pedit"`), each keyword
  option and each Yes/No answer with `_` (`"_ON"`, `"_mark"`, `"_y"`, `"_n"`),
  in `command`, `command-s`, `vl-cmdf`, a list given to them
  (`(apply 'command ...)`, `Agl:cmd-silent`) and a command sent as text
  (`vla-SendCommand`, `"_.DATALINK "`). Never a bare English name (`"undo"`,
  `"-layer"`, `"PEDIT"`, `"y"`).
- The values given to a prompt stay as they are: a layer name, a pattern, a
  point, a number, `""`. A keyword kept in a variable gets its `_` there
  (`*plt "_P"` in Make Layers).
- The commands of AggioCad and of its modules (`Agl-*`, `Dyl-*`, `Pst-*` and
  their aliases) are Lisp commands, the same in every language: a macro of the
  ribbon runs them as they are.

*Why: a French (or any other) AutoCAD reads a bare name in its own language:
`"undo"` is not one of its commands and `"y"` not one of its answers (it asks
O/N), so the program stops there. `_` makes every AutoCAD read the English name,
and `.` runs the built-in command even when a program redefined it (as Command
Optimizer redefines QSAVE and PLOT).*

### Redefining AutoCAD Commands

- A command of AutoCAD that AggioCad replaces with a Lisp command of its own
  (the output prep of Command Optimizer: `QSAVE`, `SAVEAS`, `PLOT`...) is
  **never unknown**: UNDEFINE holds for the whole session, a Lisp command for
  one drawing only, so the commands undefined in the session are kept on the
  blackboard (`*agl:undefined*`), and a drawing that starts gives them an
  autoload of their Lisp file at once, at the top of `dyl:startup`
  (`*agl:prepstubs*`; given back with `_.REDEFINE` when the file is missing). A
  native command is undefined only with its Lisp command defined in that drawing
  (`Agl:Redefine`), and only the commands whose state changes are run: none in a
  drawing opened after the first one.
- What AggioCad runs before the native command never stops it: its steps are
  caught (`Agl:PrepSafe`), a step that fails is said on the command line, the
  command it left running cancelled, and the native command runs all the same.
- The native command is called with `initdia` when it shows a dialog, `QSAVE`
  too in a drawing never saved (`DWGTITLED` 0): called by Lisp without it,
  AutoCAD asks on the command line.

*Why: a drawing whose startup stopped halfway (an error in a file just changed)
said *Unknown command* to SAVE, and a new drawing could not be saved at all; an
error in a prep step must never cost the user their work. Giving the 11 commands
back and undefining them again in every drawing took a third of a second at each
startup.*

## Presets And Materials

- The preset tools (Quick Draw, Quick Shape, the assemblies, the materials, the
  hatch presets) share one preset window, in .NET
  (`Installer\Core\Data\PresetTab.cs`, shown by
  `Installer\Windows\Engine\Presets.cs`): the same list and buttons for every
  tool. `Remote\Agl-Presets.lsp` reads and writes their presets and runs them as
  commands.
- What an object is made of is a **material** (`mt-*`, `Materials.csv`), how it
  is hatched a **hatch preset** (`hp-*`, `HatchPresets.csv`), each shared by id;
  how a preset draws it (its method, border, hatch, band settings) belongs to
  the preset, never to its material.
- An object made of a material carries the id of its material (the `AGGIOCAD`
  extended data, `DYNALISP` before AggioCad still read), never its values; the
  data of a material are in SI units, never made up.

The rest:
[Conventions/PresetsAndMaterials.md](PresetsAndMaterials.md), read
before changing Quick Draw, Quick Shape, the assemblies, the materials, the
hatch presets, the groups, the previews of a hatch or the AggioCad data of an
object.

## Catalogs

- The tool palette, the Gallery and the Components and Library tabs of the
  Manager show the **tool catalogs**, AggioCad's replacement of the Tool
  Palettes, Detail Component Manager and Content Browser of AutoCAD
  Architecture: folders of CSV files read by column name
  (`Installer\Core\Data\Catalog.cs`), never a database.
- A component is a preset of a drawing tool with a table of sizes; the catalogs
  are layered (AggioCad, the office, the user), and AggioCad writes only the
  user's layer.

The rest: [Conventions/Catalogs.md](Catalogs.md), read before changing the
tool catalogs, their palettes, tools, components and sizes, or what shows them.

## Simulation

- The simulation of a 2D detail (`Agl-Simulation`) follows the methods of the
  standards (ISO 10211, ISO 6946, ISO 13788), never one of AggioCad, and never
  guesses a value or a material: a detail with a problem is not simulated.
- What it shows over the drawing is transient; only `Pst-SimulationKeep` adds
  objects to the drawing.

The rest: [Conventions/Simulation.md](Simulation.md), read before
changing the simulation, its zones, its climates or what it shows.

## Settings

- Every setting is in the **Settings window** (`Agl-Settings`, Settings region
  of `AggioCad.mnl`, `Resources\Res\Agl-Settings.xaml`), never in a separate
  dialog or command of its own. It holds settings only, no list of commands to
  run. The Assistant, a plugin of its own (the Aggio Labs Assistant for
  AutoCAD), keeps its settings in the menu of its palette, never in AggioCad
  (see [Claude](Claude.md)).
- The window is a **window of pages** (`Engine\Pages.cs`, see
  [Windows](Windows.md)): a side bar picks the page shown, a search box finds a
  setting in every page, the page scrolls. It opens on **All settings**, its
  first item, every page one under the other, the search box focused. Then its
  pages: **General** (Language, Updates, Files and windows), **Display**
  (Display, Display wheel),
  **Startup** (Clean startup, Reopen sheet sets, Start page, Commands and
  aliases), **Overrides** (Drawing Settings, File Preferences, Converted units,
  System variables, Commands, Revisions), **Layer keys**, **Reactors** (the
  master switch, then one toggle per reactor, the commands they leave alone),
  **Presets** (the group the preset windows open on) and **Developer**
  (Developer mode), at the foot of the side bar. A section whose settings turn
  on with one switch has it at the right of its title, its settings under it,
  greyed out while it is off; every other on/off setting is a small check box
  (`Dyl.Check`); a list or a grid of its own (Display colors, the steps of
  Commands) or another tool (System variables, Revisions, Your files, Startup
  Suite, Layer Keys) opens from a small square *open* button. A new setting
  goes in the section it belongs to, a new section in its page, a new page in
  the side bar, never a window of its own. Each row and each section has a
  hint, its tooltip, a sentence or two on what it does, shown once the mouse
  stays a second on its label (never over a list), never a line more in the
  window (Samuel, 2026-12-14: a window that stays light). The search reads the
  hints too and shows each section found whole, the words found marked.
- **Everything is set from there** (Samuel, 2026-12-14): a setting also chosen
  in a tool of its own (the preferred draw order preset, the measure of the
  active time) is in the window too. A
  setting its tool reads each time it needs it, with nothing to apply, is read
  and written by `Installer\Windows\SettingsMore.cs`, never a slot of
  `Settings.cs`.
- Every setting applies to **all drawings**, never to one drawing only: it is a
  `Dynalisp*` user setting (`getenv` / `setenv`). Open drawings catch up when
  they become current (Settings sync), applying only what changed since they
  last synced. Where a value can also be chosen per drawing (the draw order
  preset), the setting is the preferred default.
- Every on/off setting is **off on a new installation**, and on only once the
  user turns it on: read it with `(= "1" (getenv "Dynalisp..."))`, never
  `(/= "0" ...)`.
- **General**, the first page, holds the choices about AggioCad itself, not
  the drawings: the **Language** of AggioCad (`DynalispLanguage`, `Agl:Lang`
  at the top of the Docs region of `AggioCad.mnl`, defined before the startup
  steps that open a window), the language its docs open in (its other
  sections: Updates, Files and windows); the ribbon and the phases are
  always in the language of the AutoCAD installed (`Agl:LangAcad`, see
  [Ribbon](Ribbon.md)). A popup, not a toggle:
  until it is saved, it is the language of the AutoCAD installed (the lcid
  ending its product key), English for a language AggioCad does not have yet. It
  is never the Language of the File Preferences (`DynalispPrefLanguage`), which
  sets the content folders and dictionaries of the drawings: the two are chosen
  apart. A new language is a row of `*agl:langs*` (and of `LANGS` in
  `Installer\Docs\BuildDocs.py` for its docs, its footer in `FOOTER` of
  `Installer\Docs\BuildSite.py` for the home page of the website,
  `index.<code>.html`).
- **Developer mode** (`DynalispDeveloper`, `Agl:DeveloperSet`) is for those who
  change AggioCad from a git clone: it shows the **AggioDevs** tab of the ribbon
  (the tools of the developers, see [Ribbon](Ribbon.md)) and adds
  the folder of AggioCad and its sub-folders to `TRUSTEDPATHS` of the current
  profile, after the paths already there, again at each startup while it is on.
  Turned off, it hides the tab and leaves the folder trusted; the uninstall
  removes it. A tool meant only for developers goes on the AggioDevs tab, never
  on the AggioCad tab alone.
- AggioCad prefers **watching and enforcing defaults** (units and grid checked
  when each drawing opens) over commands to run by hand.

- A question that offers **Remember my answer and do not ask again** (e.g.
  updating a layer that differs from its layer key) saves the answer as settings
  of the Settings window: one on/off toggle per answer (*Update them without
  asking*, *Keep them without asking*: `DynalispLayerKeyUpdate`,
  `DynalispLayerKeyKeep`), one of them on at most, both off (asked) on a new
  installation. The Settings window shows the answer remembered and takes it
  back.

*Why: one place for every setting, and nothing changes in a drawing until the
user asks for it; a page at a time, found by its side bar or by a search, keeps
the window small and lets it grow with what AggioCad adds (Samuel, 2026-12-14,
after the settings of Vivaldi and Blender); a git clone changes its files with
each branch, and AutoCAD asked again before loading each one, while a setting
of the registry stays the same on every branch (Samuel, 2026-12-11); the
language AggioCad speaks to the user is not the language of the drawings (an
English office may draw in French), so each is chosen on its own; an answer
remembered is a setting like any other, so it can always be seen and undone.*

## Reactors

- The reactors of AggioCad are in C#, in one observer of `AggioCad.Windows.dll`
  (`Installer\Windows\Reactors.cs`), never in Lisp: Auto layer keys, Auto-phase
  and Auto draw order, done in one go when the outer command ends, in a fixed
  order (Auto layer keys, then Auto-phase, then Auto draw order), with the data
  of `AggioCad.Core.dll` checked by the witness (`LayerKeys.cs`,
  `ObjectKeys.cs`, `Phases.cs`, `DrawOrder.cs`); Settings sync, which sends
  `Agl:SetSync` to a drawing made current whose `Dynalisp*` settings changed
  since it was last in front; and the event count of `Agl-Diagnostics`
  (`Agl:ReactorEvents`). The Dynalisp module has no Reactor folder.
- The observer reads the `Dynalisp*` settings as each command starts, so a
  change applies to every open drawing at once, and does nothing while
  `DynalispReactors` (the master switch of Agl-Settings) is off. Each reactor
  has its own `Dynalisp*` setting, with a toggle and a short description in the
  Reactors section of Agl-Settings; a count made for a moment and stopped when
  its command runs again (the event count) needs none.
- It never stops a command on an error: the error is kept for `Agl-Diagnostics`
  (`(Agl:Reactors)`). What only the Lisp can read (the active phase and the draw
  order preset of the drawing, kept with `vlax-ldata`) the Lisp gives it when it
  changes (`Agl:ReactorsPhase`, `Agl:ReactorsDrawOrder`), and what needs the
  Lisp to act (the settings applied by `Agl:SetSync`) is sent to the command
  line of the drawing once AutoCAD waits for a command, never run from an event.
- It counts the commands running (to act when the outer one ends, not after a
  transparent `'ZOOM`), and sets its count back to 0 when a command starts with
  no other one running (`CMDNAMES` empty or that command alone, as
  `Agl:CmdTop-p` of `AggioCad.mnl`), never relying on getting the end of every
  command it saw start.
- It watches the objects added **only while a command or a Lisp command runs**
  (`Watch` of `Reactors.cs`), and only notes their ids then: the work is done
  when the outer command ends. Objects are also added with no command running
  (the Project Navigator palette of AutoCAD Architecture, as the first drawing
  of a session opens), and a Lisp call for each of them, in the middle of that
  work, froze AutoCAD until Escape was pressed.
- A .NET plugin may watch the objects of a drawing all the time (the Plugin
  edits of Active time, `Activity.Mark`) only with a handler that **looks up its
  state and nothing else**: no Lisp call, no object opened, no write; what needs
  more is done at the end of the command or when AutoCAD is idle
  (`Application.Idle`).
- A module of the user (`MyTools`) can still have Lisp reactors: never in Apps,
  Remote or the MNL, but in its **Reactor** folder, loaded by `Agl:load` only
  while `DynalispReactors` is on. Each Reactor file registers its stop function
  with `Agl:ReactorsAdd`, creates nothing when `Agl:ReactorsOn-p` is nil, and
  its document manager callback calls `Agl:ReactorsStop` when the switch was
  turned off in another drawing; code that calls a Reactor function checks it is
  defined first (`(if Reactor>>Dyl:X ...)`).

*Why: one observer notes each object added once for every reactor, with no Lisp
call during a command, and reads its data once per session; a handler that only
looks up a dictionary costs nothing even for the thousands of objects a drawing
adds as it opens, and the changes a plugin makes without a command can only be
seen that way; the reactors belong to the AggioCad host, so the DynALisp module
keeps none. A safe way to shut every reactor down at once, plus a setting for
each one. A command whose end a reactor never gets (one run while the drawing
opens, one ended in another drawing) would leave its count stuck above 0: the
reactor would stop acting and keep collecting every object added, slowing
AutoCAD down until a command reset it.*

## User Files

- The defaults of the editable data files (aliases, Startup Suite, presets,
  materials, layer keys, draw order and system variable presets, shape
  libraries...) are committed under `Contents`. The user's edits are saved to a
  copy at the same path under `AggioCad.bundle\User` (ignored by git), read in
  place of the default.
- Read a data file with `(Agl:UserFile path)` and write it with
  `(Agl:UserFileW path)`, never the raw default path. A folder whose files are
  added and deleted (presets, libraries) uses `Agl:UserDir` / `Agl:UserDirW`
  (whole-folder copy, marked by `_UserFolder.txt`). The API is in the UserFiles
  region of `AggioCad.mnl`.
- `Agl-UserFiles` lists the copies, resets them, or makes one the default (how
  an edit is published to the committed defaults).
- What AggioCad records for the user, that is not a copy of a default (the
  active time, the pins, the previews chosen and the tasks not shared of the
  Start page, `Activity.cs`, `Previews.cs`, `Tasks.cs`; the colour of each
  project of the file tabs, `FileTabs.cs`), goes in a folder of its own under
  `User` (`User\Start`): kept with the user's files by Saved settings and the
  setup, never listed by `Agl-UserFiles`, never made a default, never in a
  report.
- A file AggioCad keeps for the user (in `User\Start`, or the tasks kept with a
  project) **starts with a header** that names its columns, and a new format
  changes that header (a list without header, `Pinned.txt`, takes another name
  instead). Its reader keeps reading the former formats; its writer rewrites it
  only when its header is one it knows (`KeptFile.Check`,
  `Installer\Windows\Engine\KeptFile.cs`): a file of a newer format is read for
  what can be read and left as it is, the action refused and said
  (`Left as it is` in `(Agl:Activity)`, `(Agl:RibbonFileTabs)` and
  Agl-Diagnostics), never rewritten in an older format.
- **Saved settings** are an `AggioCad Settings <date>` folder (a
  `DynALisp Settings <date>` folder with its `DynALisp-Settings.txt`, saved
  before AggioCad, is read the same: `Agl:SetsFileIn`): `AggioCad-Settings.txt`
  (the `Dynalisp*` user settings as `Name=Value` lines), `User\` and
  `Modules\MyTools\`. Export settings / Import settings of Agl-UserFiles
  (`Agl:SetsExport` / `Agl:SetsImport`), the uninstall and the setup read and
  write the same format: change `AggioCad.mnl` and `Installer\AggioCad.iss`
  together. A setting that only means something on this computer (a stamp, a
  profile name, a path) goes in `*agl:setslocal*` and `LocalSettings`, never
  saved.

- A data file read again and again (the presets, the layer keys) is **kept in
  memory** with the date and size of its files (`*pst:readcache*`,
  `*lk:readcache*`), read again only when one changed, and dropped by every
  writer of AggioCad (`Remote>>Agl:PresetWrite`, `Remote>>Agl:LayerKeyWrite`,
  `Remote>>Agl:GroupsWriteOf`). A cache never outlives a change it cannot see: a
  file changed by hand or by another drawing has another date or size.
- A CSV data file of a module is read with `Agl:CsvRead` (`Agl:CsvHead` for its
  header), never with a new reader of its own, and written with `Agl:CsvWrite`,
  never `Remote>>LM:writecsv` alone: while **AggioCad.Core.dll**
  (`Installer\Core`, the core of AggioCad in .NET) is loaded, `Agl:Data` reads
  each file once per session of AutoCAD for every drawing, read again when its
  date or size changes, and `Agl:CsvWrite` tells it a file was written
  (`Agl:DataDrop`); without it, the Lisp side reads the file itself
  (`Remote>>Agl:CsvReadLisp`), the same rows. The files of the Startup Suite,
  read by `AggioCad.mnl` itself (`StartupSuite.csv`, `Aliases.csv`), go through
  `Agl:SuiteCsv` and `Agl:SuiteCsvDone`, which do the same.
- What is made from the data files the same way in every drawing and is slow to
  make (the 860 assemblies read and fixed, what Quick Draw shows of them) is
  **kept for the session** on the blackboard with `Remote>>Agl:SessionKept`
  (`*qd:asmreadbb*`, `*qd:asmshowsbb*`), with what it was made from that every
  drawing reads alike (`Remote>>Agl:SessionStamps`): the date and size of its
  files (`Remote>>Agl:PresetStamps`), the count of the data files written in the
  session (`*agl:datawrites*`, raised by `Agl:CsvWrite`), the date of the
  defaults and of the files of its code, and what the caller adds (the units and
  system variables it depends on). A drawing finds it there instead of making it
  again.
- A data file made from the code (the index of the Startup Suite,
  `StartupSuite.csv`) is made again only for the files changed since it was
  written: when an Apps file is newer, `Agl:Suite` parses that file again and
  keeps the commands of the others from the index; `Agl-SuiteUpdate` parses them
  all.

*Why: the defaults stay in git, each user's edits stay out of it. A file of 860
assemblies parsed on each call made every tab of the Manager, and every object a
reactor names, take seconds; the 200 Apps files parsed again after each
`git pull` added 2 s to the next drawing opened; a file read by the .NET core is
divided once for the whole session, not once in each drawing, and the drawings
never see two versions of it; the assemblies read and what Quick Draw shows of
them took 2.5 s in each new drawing. What AggioCad records for the user (the
time spent in each drawing) is theirs: it stays on their computer with their
other files, apart from the copies that can be published as defaults. The `User`
folder is ignored by git, so a branch changed keeps it, but the code of an older
branch runs against it: it does not know what a newer one added, and must never
rewrite it in its own format (a branch made before the five measures of the
active time would have read their columns as the name of the drawing).*

## Project Files

- Data that belongs to a project (its revisions) is kept in an `AggioCad` folder
  beside its `.apj` (its `DynALisp` folder while the project has only that one),
  never in a setting or the `User` folder, and read again just before it is
  written.

The rest: [Conventions/ProjectFiles.md](ProjectFiles.md), read
before changing data kept with a project (the revisions).

## Versions And Updates

- The version is the `AppVersion` of `PackageContents.xml`, and only there;
  raise it with its `CHANGELOG.md` section, in a commit of its own.
- `CHANGELOG.md` (and `CHANGELOG.fr.md`) is **What's New**, for the users only:
  a change they see adds its `### <kind>: <title>` (`New`, `Change` or `Fix`)
  and a few lines that say what they gain, then where to find it (a new feature
  told the most, a fix in its title and one sentence at most), to `## Next` when
  it is merged, a picture only when it shows what the text cannot (shown at its
  true size, never enlarged), no link; never how the code changed.
- `Installer\Docs\CHANGELOG.dev.md` is **What's New for Developers**: each pull
  request adds its `### #<number> <title>` section and a line per change to its
  `## Next` when it is merged, in English, what users see or not.
- AggioCad 2.0 runs in AutoCAD 2025 and later; 1.x, for AutoCAD 2015 to 2024,
  lives on the branch `release/1.x` (fixes only).
- A .NET plugin is built for .NET 8 (AutoCAD 2025 and 2026) and for .NET 10
  (AutoCAD 2027 and later, `Net10`), both committed; the Lisp checks its
  function is defined before using it.
- The core of AggioCad in .NET (`Installer\Core`, `AggioCad.Core.dll`) takes
  over from Lisp one step at a time; each of its functions gives what the Lisp
  code it replaces gives (checked against witness files taken in AutoCAD,
  `Installer\Core\Tests\Witness`), and that code stays for when it is not
  loaded, except the windows of the Manager and the Settings window, whose Lisp
  goes once they are in .NET.

The rest:
[Conventions/VersionsAndUpdates.md](VersionsAndUpdates.md), read
before changing the version, a release, the setup or the uninstall, or a .NET
plugin.

## Code And Files

- Every file follows the **conventions of Aggio Labs** of its kind
  (`conventions` of `Aggio-Labs/.github`): *Files* for every text file
  (encoding, line ends, indentation, width, header), then *C#*, *Python*,
  *AutoLISP*, *HTML*, *CSS* and *PowerShell*. Their settings are exact copies,
  never edited here: `.editorconfig` and `.gitattributes` down to their line
  `# --- This repository ---`, and the files of `.github\linters`.
- Below that line, the exceptions of AggioCad: the code of Lee Mac and gileCAD
  (`Apps`, `Remote`, `Trash` of their modules), kept as it comes; the project
  templates written by AutoCAD (`Res\Templates`); the data files (`*.csv`,
  `*.txt`), which keep their encoding and their spaces; the witness files of
  the tests and `DocsPages.txt`, whose bytes are compared (`-text`).
- The culture rules of .NET (CA1305, CA1307, CA1310) break the build of every
  project of `Installer` (`Installer\Analyzers.globalconfig`, read through
  `Installer\Directory.Build.props`, and kept errors by `.editorconfig`).
- The Python scripts (`Installer\**\*.py`, `.vscode\lmsnippets.py`) pass
  `ruff check` and `ruff format --check` with `.github\linters\ruff.toml`;
  name `.vscode\lmsnippets.py` on the command line, since Ruff skips a hidden
  folder. Each script describes itself in its docstring, which `--help` shows.
- The AutoLISP of the host and of the Dynalisp module passes
  `Installer\Check\Lisp.py`: the `;;` header of each file, a `;;;` block right
  above each `defun` (a helper defined inside a function too), the parentheses,
  the commands called by their international name, and no variable set without
  being declared but those of `Installer\Check\Lisp.txt` (a local of a caller,
  set on purpose; the names with a prefix are listed apart, not reviewed yet).
  A function that is not a command is named `Prefix:Name` (`Agl:LayTransfer`),
  so a name with a dash is always a command.
- VS Code (`.vscode`) recommends the extensions of these conventions, sets the
  formatter of AutoLISP as the AutoLISP convention says, and points Ruff,
  Stylelint and PSScriptAnalyzer to `.github\linters`.

*Why: the rules of a language are the same in every repository of Aggio Labs,
so they live in one place and each editor applies them by itself; AutoCAD,
Excel and the authors of third-party code write their files in their own way,
and rewriting them would break what reads them or hide their real changes.*

## Git

Every change follows the **Git convention of Aggio Labs**
(`conventions/Git.md` of `Aggio-Labs/.github`): branches named
`<kind>/<what-it-does>`, one commit per step staged by path, pushed as the work
goes, never rewritten, merged by pull request when the owner asks. What
AggioCad adds:

- **`main` always loads in AutoCAD**: git clones `git pull` it and releases are
  tagged from it. A commit leaves AggioCad loading.
- **Tried in AutoCAD**: a branch is merged once the user has tried it in
  AutoCAD and asks for it. A branch the user is asked to try has `main` merged
  into it first and the DLLs built again when both changed them: the user's
  files (`User`) stay when a git clone changes branch, and a branch older than
  `main` would run the code `main` replaced against them (no active time, no
  colour kept, on a branch made before them).
- **Batches**: the changes of a period of work go together on one work branch,
  committed step by step, and are tried in AutoCAD **once**, together, by the
  user: then the branch is merged as one pull request. A fix found while trying
  them goes on the same branch, never in a merge of its own; a new batch starts
  from `main` once the last one is merged.
- **A step is committed whole**: a tool with its docs page, its rows of
  `StartupSuite.csv` and `Aliases.csv`, its ribbon row with `AggioCad.cuix`
  built again, and the convention it brings in the core or the file of its
  topic. A file the user changed that is not part of the step is left out and
  named in the reply; a file made by AutoCAD (a crash report, a backup) goes in
  `.gitignore`. Work found uncommitted at the start of a session is committed
  first, or moved to its branch, before anything new.
- **Versions**: a version raised (`AppVersion` and its `CHANGELOG.md` section)
  is one commit of its own; the `v<version>` tag is pushed only when the user
  asks for the release, as a plain tag (`git tag v2.3 origin/main`), never an
  annotated one (`-a`): an annotated tag carries the email of its author, and
  GitHub refuses it when that email is private (GH007).
- **Rules of GitHub**: the rulesets of the Git convention, imported as they
  are, with no bypass: the workflows that build the pictures of the windows and
  the ribbon commit them to the work branch only (on `main` they are an
  artifact of the run), and the docs workflow pushes to AggioCad.docs with its
  deploy key.

*Why: each merge is a `git pull`, an index of the Startup Suite made again and a
test in AutoCAD for the user, so changes tried and merged in batches cost that
once, not after every fix; a step committed whole leaves every tool with its
docs, its commands and its ribbon. These rules come from AggioCad and stay here;
the Git convention of Aggio Labs holds only what every repository shares
(Samuel, 2026-12-13).*

## AI Models

- `AGENTS.md`, at the root of each repository of AggioCad (`AggioCad.bundle`,
  `AggioCad`, `AggioCad.docs`), is the entry point of every AI model or coding
  agent (Claude Code, Codex, Cursor, Copilot, Gemini...): what the repository
  is, the conventions to read first, the checks to run. It only points to the
  rules: they live in the files of `Conventions`, never in `AGENTS.md`.
- In this repository it ends by importing the core (`@Conventions/README.md`),
  which Claude Code loads in every session; the other models read that line as
  a pointer.
- A repository of AggioCad has **no `CLAUDE.md`**, and no `CLAUDE.local.md`:
  Claude Code (2.1.281 and later) reads `AGENTS.md` only when neither is there.
  Instructions of one's own for Claude go in `~/.claude/CLAUDE.md`, or with
  **Project instructions** set to `claude-md-and-agents-md` in `/config`.
- The `AGENTS.md` of `AggioCad.docs` is written by `Installer\Docs\BuildSite.py`
  (`AGENTS`), like its README, never edited in that repository; `BuildSite.py`
  removes a `CLAUDE.md` left there.

*Why: every model reads `AGENTS.md`, Claude Code too when no `CLAUDE.md` takes
its place; one entry file pointing to the conventions keeps the rules in one
place and the root of the repository short (Samuel, 2026-12-13; see
`conventions/NewRepository.md` of `Aggio-Labs/.github`).*

## Markdown

- Every Markdown file of AggioCad follows the **Markdown convention of Aggio
  Labs** (`conventions/Markdown.md` of `Aggio-Labs/.github`, its settings in
  `.markdownlint.jsonc`, an exact copy). It covers the files a program writes
  too: What's New, the README and `AGENTS.md` of `AggioCad.docs`, the release
  notes. The *Markdown* workflow calls the shared one on each push, and checks
  the release notes of the version too.
- What's New in AutoCAD and `BuildDocs.py` join the lines of a paragraph or a
  bullet. The release notes keep each bullet on one line (GitHub shows each line
  end of a release as a line break) and turn off MD013, MD033 and MD041 in their
  first line (a picture needs its width, the title of the release is apart).

*Why: one style for every Markdown file of Aggio Labs, checked by a tool, kept
in one place so it is the same in every repository (Samuel, 2026-12-13).*

## Ribbon

- The ribbon is generated by `Installer\Ribbon\BuildRibbon.py` from
  `Ribbon.csv`, never edited in the CUI editor: the AggioCad tab for the host,
  its AggioDevs tab for the tools of its developers
  (`Installer\Ribbon\AggioDevs\Ribbon.csv`, shown only in Developer mode), a tab
  of its own for each module (`Modules\<Module>\Ribbon\Ribbon.csv`). A new main
  command gets its row on the tab of its module, its icon and its row in each
  `Ribbon.<code>.csv` in the same change.

The rest: [Conventions/Ribbon.md](Ribbon.md), read before changing
the ribbon, its icons, its translations, its plugin or a right-click menu.

## Windows

- A new window is a WPF `.xaml` file of the `Res` folder of its module, without
  code, shown with `Agl:WinShow`, never a `.dcl`; its picture in the docs is
  drawn by `Installer\Windows\Shots` (a row of `Shots.csv`).
- Every window has an **Open Docs** button and its docs page; windows are
  minimal, their labels short, never explained in parentheses.
- A window is never seen before it is drawn (no white window): it is shown
  hidden until its layout has settled (`Engine\Reveal.cs`), as `Session.Show`
  and the Manager do for every window.

The rest: [Conventions/Windows.md](Windows.md), read before changing
a window (WPF or DCL), its picture in the docs or the Manager.

## Docs

- Every tool has two pages of the same name, its **User Guide** (`Docs`, for the
  user, English and French) and its **Developer docs** (`DevDocs`, for the code,
  English only), made in the same change as the tool.
- A page that has its French copy is changed in both; run `python
  Installer\Docs\BuildDocs.py` after adding, moving or translating a page, or
  changing a command or a default alias (it writes the commands of each page),
  and commit what it changed.
- A User Guide page is short and plain: what the user does and sees in AutoCAD,
  never a programming language, plugin, file format or other technical word
  (they go in the Developer docs); its pictures at their true size, never
  enlarged to fill the column but scaled down when wider than it, drawn twice,
  in AggioCad Dark for the dark mode of the website and in the light theme for
  its light mode, without the title bar of the window; a large window of several
  sections gets one picture per section, each with its buttons described under
  it.

The rest: [Conventions/Docs.md](Docs.md), read before changing a
docs page, the docs website or their translation.

## Claude

- The Assistant is a plugin of its own, the Aggio Labs Assistant for AutoCAD
  (`Aggio-Labs/Assistant-forAutocad`), installed apart with its own ribbon and
  commands: AggioCad has no command, button or setting of it, nor any tool that
  asks Claude, and is only its extension (`Remote\Agl-Assistant.lsp`), quiet
  without it.

The rest: [Conventions/Claude.md](Claude.md), read before changing
the extension of the Assistant or anything that asks Claude.

## Diagnostics

- What goes wrong is found with **`Agl-Diagnostics`** (`Apps\Troubleshooting`):
  one section per part (AggioCad, AutoCAD, Conflicts, Startup Suite, Settings,
  Reactors, Interface, Drawing), each a `dg:s-*` function and a
  `Pst-Diagnostics*` child run alone, all of them in the full report.
- A tool that adds a startup step, a reactor, a data file, a setting or a way to
  conflict with other programs **adds its check** to the section it belongs to,
  in the same change: a problem is a `dg:bad` line (`[!]`, listed again at the
  top of the report), what is only worth knowing a `dg:note`.
- The startup keeps what it did for the report: its time, warnings and notes
  (`*agl:startms*`, `*agl:startwarn*`, `*agl:startnote*`), the time of each of
  its steps (`*agl:steptimes*`, marked by `Agl:StartupMark`: the time since the
  mark before; a window a step shows the user, What's new, is shown through
  `Agl:StartupWait`, so the time it stays open is not counted) and the Remote
  and Reactor files that failed to load and their time (`*agl:loaderrs*`,
  `*agl:loadtimes*`). A new startup step goes through `Agl:StartupStep`, so its
  errors and its time are kept.
- A report is **written to a text file** of `%TEMP%` and opened in the text
  editor (`dg:write`, `dg:open`), never printed on the command line, which keeps
  only what to do next.
- A report never holds the user's profile folder, user name or computer name
  (`dg:anon`), since it is sent in a **public** GitHub issue of AggioCad.bundle
  (`*agl:gitrepo*`) that the user opens, reads and submits; AggioCad never sends
  anything by itself. *Report a problem* of the Start page makes the report
  itself (`*dg:forissue*`, `Agl:StartPageIssue`): the user only says what
  happened, and still reads and submits the issue. The drawing itself is never
  part of it.

*Why: a user can send a whole picture of their setup in one click, and a problem
shows in the report the day its tool is added; a file reads, copies and attaches
better than the command line; and nothing private is published without the user
seeing it first.*

## Tests

- The code of the .NET plugins is tested by `dotnet test`
  (`Installer\<Plugin>\Tests`), here and in the workflows. The Lisp, and the
  plugins inside AutoCAD, by the **console test bench** (`Installer\Console`):
  `powershell -ExecutionPolicy Bypass -File Installer\Console\Run.ps1` on a
  computer with AutoCAD 2025 or later runs AggioCad in the **AutoCAD Core
  Console** (`accoreconsole.exe`, AutoCAD without its window), in a profile of
  its own, and prints the tests that failed (`-Filter "Csv*"` for some of them,
  `-AutoCAD 2026` for another version, `Get-Help` for the rest). It is not run
  in GitHub, which has no AutoCAD.
- It loads `AggioCad.Core.dll`, runs the startup of `AggioCad.mnl` as a drawing
  that opens, loads each Lisp file of the bundle alone, then runs the tests of
  `Installer\Console\Tests`: a Lisp file per topic, loaded in the order of their
  names (`10-Startup.lsp`, `20-Load.lsp`...), each adding its tests with
  `Bench:Test` and checking with `Bench:Equal` and `Bench:True`
  (`Installer\Console\Bench.lsp` says how). A test writes only in the folder of
  the run (`*bench:work*`, in `%TEMP%\AggioCad\Bench`), never in `User` or the
  bundle (only the startup writes there, as in AutoCAD: the index of the Startup
  Suite, `User\Resources\StartupSuite.csv`). The AggioCad installed in
  `ApplicationPlugins` is left out of the support path (the autoloader adds it
  to the Core Console too); when its `AGLB.txt` is still found first, no test
  runs.
- The Core Console has no window and **no ActiveX** (`vla-`, `vlax-`:
  `vlax-get-acad-object` gives nil there): a test stopped by ActiveX is
  skipped there, and the startup sets nothing of ActiveX but goes on
  (`*acad:obj` nil), each step that needs it stopped by its own error. Code
  that needs neither (reading the data files, the paths, the settings, the
  objects through `entget` and `entmake`) is tested there.
- **Every command** is run once by `Installer\Console\Commands.ps1`: a Core
  Console per command of the Startup Suite (AggioCad, Dynalisp, LeeMac), one at
  a time (`-Jobs` up to 4), AggioCad started first, the run stopped after five
  crashes; the line `BENCHINPUT` answers its first question. It lists each
  command as PASS (ran to its end), ASKS (asked a question, its prompt shown),
  SKIP (needs ActiveX or a dialog box), CRASH (a fatal error of AutoCAD: it
  closes the error report), ERROR or STUCK (still running at the time limit) in
  `%TEMP%\AggioCad\Commands\commands.txt` (`-Command "AGL-*"` for some of them).
  The commands that print, publish or write the registry of the user's AutoCAD
  are left out (`-Exclude`). Run it after a change that many commands share (the
  startup, a Remote file), in a clone of its own: the commands may change its
  `User` folder and data files. `60-Commands.lsp` checks that every command of
  the Startup Suite, alias and ribbon button names a command that exists.
- A fix of Lisp code that can run in the Core Console adds the test that would
  have caught it, in the file of its topic; a new data file, a new reader or a new
  function of the core is tested there too (`40-Core.lsp` compares what the core
  and the Lisp read of every CSV file of the bundle).

*Why: the Lisp was only tried by hand in AutoCAD, after each change; the Core
Console starts in seconds, without a window, and shows a file that no longer
loads, a reader that changed or the core reading a file otherwise than the Lisp
before anyone opens AutoCAD (Samuel, 2026-12-18).*

## Spell Dictionaries

- The custom dictionaries are `Res\Dictionaries\<code>.cus` with their
  `<code>-def.csv`; `DCTCUST` is never set again automatically.

The rest: [Conventions/SpellDictionaries.md](SpellDictionaries.md),
read before changing a spell dictionary.
