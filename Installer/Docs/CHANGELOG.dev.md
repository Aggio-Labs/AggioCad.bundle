# What's New for Developers

Every change merged into `main`, newest first, for the people who read or change
the code: each pull request under its number and title, then a line for each
thing it changed. The docs website shows it as the What's New of the Developer
docs (`dev/whats-new.html`, written by `Installer/Docs/BuildSite.py`); the
What's New of the users is `CHANGELOG.md`. English only.

A pull request adds its `### #<number> <title>` section at the top of `## Next`
when it is merged (its number is known once it is opened), with a bullet for
each change: the part it touches first (a tool, a window, a plugin, a file, the
docs), then what changed, in a few words: one short bullet (under 150
characters, its lines wrapped at 80), the main names in backticks, a handful of
lines per pull request, related changes on one line. The details stay in the
pull request and in git. Changes made on `main` directly go under
`### Commits on main`. A release renames `## Next` to `## <version> - <date>`,
as in `CHANGELOG.md`, and starts a new `## Next`. The versions up to 2.1 were
filled in once from the history of git: their lines are the summary lines of the
commits.

## Next

### #131 Fix the startup when the aliases have a user copy

- `Agl:AliasRead` called `rassoc`, not in AutoLISP: with a user copy of
  `Aliases.csv` the startup stopped there; now `member` on the commands
- Bench test: `Agl:AliasRead` with a user copy of the aliases

### Component layouts: Row, Ends, Surface

- Core: `Layout` of a component (`Catalog.Layouts`, `LayoutOf`,
  `LayoutValues`; Problems for a layout of another method), `Spacing` and
  `Joint` size columns of a Row; Surface puts `Method` Pick and `View` Surface
  over the preset (`Catalog.Overrides`); `Agl:CatalogRun` gives the layout
  last; the Components tab edits it (column 10, list `clo`); 1 test
- Lisp (`Agl-ToolPalette.lsp`): `Agl:ComponentLaidRun`, `Agl:ComponentLaid`,
  the second point read by a `grread` loop that shows the pieces
  (`Agl:ComponentEnd`, `Agl:ComponentShow`, `Agl:ComponentSnap`,
  `Agl:ComponentOrtho`), `Agl:ComponentSpots`, `Agl:ComponentLength` (a length
  with its unit)
- Catalog of AggioCad: Studs In A Row, Jamb Studs, Gravel Fill

### The Components tab of the Manager

- `Agl-Components` (`Apps/Draw/Agl-Components.lsp`, a row of `*agl:mgrtabs*`):
  the components of the catalogs edited as presets in
  `Res/Agl-Components.xaml`, shown by `(Agl:ComponentWindow file ctx)`
  (`ComponentKind` of `PresetTabs.cs`), previews given by the Lisp at -3
  (`("specs" (id . spec) ...)`)
- Core: `ComponentTab` (`RowOf`, `SizesOf`, `RowCheck`, `Write` to the user's
  layer: `PutRow`, `PutSizes`, `ResetRow`, `HideRow`); `PresetTab.Write`
  virtual; `TabKind.FileOf` names the file in the message when a save fails;
  `Agl:CatalogComponents`; 2 tests
- `Agl:ToolPaletteShown`: the palette is shown again once the components are
  saved
- Shots: `Agl-Components.txt`, picture `Agl-Components-window.png`

### Component sizes in the drawing

- A component drawn keeps `Component`, `Size` and `Piece` in the AggioCad data
  of every object it makes; a piece of Quick Shape also its point and angle in
  the extended data `AGGIOCAD_PIECE` (1011, 1013), moved with the object
  (`Agl:QuickShapePiece`, `qs:tags` bound by `Agl:ToolRun`)
- Properties: rows Component and Size of every entity, Size a list
  (`IDynamicEnumProperty`, `Installer/Properties/Component.cs`, a reference to
  `AggioCad.Core.dll`); a size picked sends `(Agl:ComponentSize handles size)`,
  which draws each piece of Quick Shape again in place; `(Agl:ComponentRows)`
  and its check in Agl-Diagnostics
- Core: `Agl:CatalogRun` takes a component id and gives the id of the component
  last; `Agl:CatalogSizes`

### #127 Add the console test bench (accoreconsole)

- New `Installer/Console`: `Run.ps1` runs AggioCad in the AutoCAD Core Console
  (`accoreconsole.exe`), isolated profile, timeout, summary and exit code
- `Bench.lsp`: `Bench:Test`, `Bench:Equal`, `Bench:True`, `Bench:Skip`; core
  loaded by `NETLOAD`; ActiveX errors skipped;
  `results.txt` in `%TEMP%`
- Tests: startup, each Lisp file loaded alone, CSV functions, core against
  Lisp for every CSV file of the bundle, data of a drawing
- `AggioCad.mnl`: the startup goes on without ActiveX (`*acad:obj` nil)
- `AggioCad.Core.dll` reads a file with a byte order mark in its encoding, as
  `open` does in AutoCAD 2027 (the French texts of UTF-8 files no longer
  differ between the core and the Lisp)
- `Commands.ps1` runs every command of the Startup Suite once, a Core Console
  per command (PASS, ASKS, SKIP, CRASH, ERROR, STUCK); `60-Commands.lsp`
  checks that every command, alias and ribbon button exists; `Common.ps1`
  holds what both scripts share
- A command that needs a dialog box or `STARTAPP` (missing in the Core
  Console) is SKIP, not ERROR
- Fixes found by the first run of every command: `Agl-DrawOrder` (its local
  `ldo:scan` hid the function, now `ldo:found`); `Dyl:LayerMake` takes `Majr`
  as the major group only in the Major column (`C-TOPO-MAJR`);
  `Dyl-LayerImportFromCsv` finds its presets in the `Res` folder of the module
- The ten missing plan presets (`preset_arch_ceiling.csv` ... `preset_mechanical.csv`)
  made from `preset_arch_floor.csv`: same layers, those of the plan in color
  (the floor plan color of the layer, else a color per major group), the others
  ACI 8
- Removed: the 212 MyTools rows of `StartupSuite.csv`; the Quick Draw presets
  `cu-Test` and `cu-ModularBrick` and their aliases
- Conventions: *Tests*; `AGENTS.md`; `Lisp.py` reads `Installer/Console`

### #126 Add the tool catalogs and the tool palette

- Core: `Catalog.cs` reads the tool catalogs (palettes, tools, components,
  sizes) from CSV folders by column name, layered AggioCad, office, user
- A component is a Quick Shape or Quick Draw preset with a table of sizes;
  `Catalog.Apply` puts a size over the preset row
- `Res/Catalogs/AggioCad`: the first catalog, built from the presets shipped;
  `Conventions/Catalogs.md`
- Tool palette (`Agl-ToolPalette`, alias TLP): a `PaletteSet` of AutoCAD
  (`Installer/Windows/ToolPalette.cs`, `Theme.ApplyTo`) with search, a pill per
  palette and a tile per tool, previews made by the Lisp
  (`Apps/Draw/Agl-ToolPalette.lsp`); a click sends `(Agl:ToolRun id size)`
- Core: `Agl:CatalogTools`, `Agl:CatalogRun` (`Catalog.Overrides`,
  `Catalog.PresetOf`), `Agl:CatalogProblems`
- Quick Draw: `Agl:QuickDrawBandOpts` gave `T` for the end angle, miter limit,
  lap and joints of a preset with Custom band settings (`(and on value)`), so
  Linear and Offset stopped with *bad argument type: numberp: T*
- Aliases: the user copy of `Aliases.csv` gets the new default aliases
  (`Agl:AliasRows`/`Agl:AliasRead`, `Aliases.Rows`/`Read`); a default alias the
  user removed is written as a row with an empty command, so it stays removed

### #128 Import the rulesets with no bypass

- Conventions, *Rules of GitHub*: no bypass of `main.json`, since no workflow
  pushes to `main` here

### #121 Check the code on each push with the shared workflows

- `.github/workflows/checks.yml`: the shared checks of Aggio Labs (files,
  Python, HTML, CSS, PowerShell) and `Boundary.py`, `Lisp.py`,
  `BuildDocs.py --check`
- `.htmlvalidateignore` leaves out the Lee Mac pages and those of the
  templates

### #120 Follow the C# convention with StyleCop and XML comments

- StyleCop.Analyzers and the XML documentation on in every project
  (`Installer/Directory.Build.props`); members ordered, spaced and written as
  StyleCop asks, accessibility always written
- The `//` comment above a type or member is now its `/// <summary>`; about
  3,400 members still have none (warnings SA1600, CS1591)

### #119 Bring the style sheet, the pages and Build.ps1 to their conventions

- CSS: `docs.css` passes Stylelint, one declaration a line, its colours all
  custom properties; the sketch classes `sk-ha`...`sk-hd` (were `sk-hA`...)
- HTML: no inline style; the pages of the host and of Dynalisp pass
  html-validate
- PowerShell: `Build.ps1` has a help block (`Get-Help`) and passes
  PSScriptAnalyzer

### #118 Follow the AutoLISP conventions and check them

- AutoLISP: every function has its `;;;` block right above it, every file its
  `;;` header (copyright, or the credit of its author)
- Names: a function that is not a command is named `Prefix:Name`
  (`Agl:LayTransfer`, `Dyl:LayerFilter`, `Dyl:LayerMake`...); the former names
  a user module may call still work
- Check: `Installer/Check/Lisp.py` also checks the headers, the blocks, the
  parentheses and the international command names; the variables with a
  prefix are listed apart in `Lisp.txt`, not reviewed yet

### #117 Bring the Python scripts to the Python convention

- Python: every script formatted and checked by Ruff (`ruff.toml` of Aggio
  Labs), f-strings, files opened with `with`, lines of 100 characters
- Docstrings: each script describes itself and shows it with `--help`
  (`argparse`, the same options); every function says what it does
- Fix: lmsnippets.py no longer repeats the Requires line of a snippet
- AGENTS.md and the conventions say how to run Ruff

### #116 Remove the trailing spaces and end every file with a line end

- Whitespace: no space at the end of a line in the AutoLISP, the MNL and the
  docs pages; a line end at the end of every file (third-party code, templates,
  witness files, CSV and TXT left as they are)

### #115 Copy the shared settings of Aggio Labs

- Settings: `.editorconfig`, `.gitattributes` and `.github/linters` copied from
  Aggio-Labs/.github, with the exceptions of AggioCad; `Sample.pat` stored LF
- VS Code: the AutoLISP formatter, the linters and the recommended extensions
- Conventions: *Code And Files* added, *Git* and *Markdown* point to Aggio
  Labs; BuildSite.py gives AggioCad.docs its settings

### #125 Choose the display of layer 0 and of the non-plotting layers

- Display colors: `Rule` (Core `Modes.cs`: the colour of the mode, own, or a
  colour chosen) for layer 0 and the layers that do not plot (Plot off, and
  Defpoints: `Modes.NeverPlots`), in every mode; `Frame.Zero`, layer 0 first
- Settings `DynalispDisplayColorsLayer0`, `...Layer0Color`, `...NoPlot` ("1"
  own, as Keep non-plotting layers wrote it), `...NoPlotColor`: rows of the
  Display colors window (`dz0`, `dzc`, `dnp`, `dnc`) in place of the `dcn`
  check box; the `dcn` slot of the Lisp and the witness unchanged
- Scaled lineweights: `DynalispScaledLineweightsLayer0`, `...NoPlot`
  (hundredths of mm, `Widths.Chosen`), `Wide.Chosen` before the pen; new
  window `Agl-Settings-Lineweights.xaml` (`lw0`, `lwn`), open button `slm`
- Both read and written by `SettingsMore.cs` (`Rules`, slots `dcl` and `slw`
  given to the Lisp); listed by DIAG-INTERFACE

### #114 Settings in pages with a side bar and a search

- Windows engine: windows of pages, `Engine/Pages.cs`, `Win.Page` (`"*"` the
  main page), `Win.Search`, `Win.PageTitle`, the search marks what it finds
  (`Dyl.Mark`) and reads the tooltips, the hints of the rows
- `Agl-Settings.xaml` rebuilt as pages; the Display, Drawing Settings, File
  Preferences and Converted units windows are now sections of its pages
- Open Docs is a small link at the bottom left of every window
  (`Dyl.DocsLink`), a test before the Windows convention changes
- Shots: a section of a window of pages is drawn on its page (`ShowOf`)
- Everything set from Settings: `SettingsMore.cs` reads and writes the
  settings read where they are used (reactor commands, preferred draw order
  preset, measure shown, ribbon parts off, texts redrawn by
  Display colors); open buttons 9 to 11 (User Files, Startup Suite, Layer
  Keys) and 20 (window places reset in .NET)
- The window opens on All settings, its search box focused, and comes back to
  the page shown after a command
- Agl-SysVars: `consp nil` on a profile without rows (`nth` of `nil` in
  `sv:boxval` and `sv:vals`), the Default profile shipped empty
- Preset windows: Set default removed; one setting, Group shown at opening
  (`DynalispPresetShowLast`): All each time, or the group shown last, kept in
  `DynalispPresetShow<tool>` by `PresetTabs.cs` as the window closes

### #124 Add the Display wheel, display choices in a ring at the cursor

- `Installer/Windows/Wheel.cs`: a see-through ring at the cursor (WPF,
  `WS_EX_NOACTIVATE`, `Theme.Brushes`), its segments from
  `DynalispDisplayWheelSlot1` to `8` (`WheelItems`: menus `slw`, `dcl`, `phs`,
  their values, `aph`, `lwm`), 4 or 8 of them
- Its shortcut (`DynalispDisplayWheelKey`: a key or a side button of the mouse,
  `Ctrl+W` while not set, `None`: none)
  caught in `Application.PreTranslateMessage`, only in the main window of
  AutoCAD with no dialog open; held and released over a segment, it picks it
- A choice sends `(Agl:WheelDo what value)` (`AggioCad.mnl`) when the drawing
  is quiescent, else at idle once the command ends; the colors or lineweights
  in use, clicked again, send an empty value (turned off)
- New host App `Agl-DisplayWheel` (alias `DW`, Drawing Behaviors), its icon,
  docs EN/FR and DevDocs; `(Agl:DisplayWheel "Status")` in Agl-Diagnostics
- Agl-Settings > Display > Display wheel (`SettingsMore.cs`), its shortcut box
  `agl:Win.Shortcut` (`Engine/Shortcut.cs`); the segments are chosen on the
  wheel drawn (`agl:WheelPreview`, `Engine/WheelPreview.cs`), their lists
  `wh1` to `wh8` hidden
- `AcadShortcuts.cs`: the Shortcut keys of every CUIx loaded (menu groups, read
  off the main thread as zips) and the keys AutoCAD keeps; a clash is named
  under the box (`whkNote`, `ShortcutBox.Clash`) and in the wheel status
- `PlotStyleCheck.cs`: in Plot style, a tab with no plot style table (or one
  not found in the plot style folders) is shown as Not set by
  `Wide.Width` and `Paints.PaintOf`, the setting kept; said at the command
  line (once per drawing, tab and table), by `(Agl:PlotStyleTable)` after the
  setters, in the Settings window (`Session.Note`) and on the wheel segments

### #123 Time Display colors, Scaled lineweights and the reactors in DIAG-RECORD

- `Installer/Ribbon/Plugin/Steps.cs`, linked in DisplayColors, Lineweights and
  Windows: steps named and timed only while a recording runs
- Each plugin publishes a `Func<bool, object>` in the AppDomain data
  (`AggioCad.Work.<source>`); `Recorder.Collect` takes its steps each second
- Bursts of 5 ms or more named in the stalls; summaries give the time of each
  plugin (ribbon, display colors, scaled lineweights, reactors)
- Recorder: the commands of the minute by name in its summary and in a Bug
  now; the restack of Auto draw order after a layer command is its own step

### #122 Show the lineweight and the properties of the object under the cursor

- New host App `Agl-LineweightMonitor` (alias `LWM`, Troubleshooting): toggles
  `(Agl:LineweightMonitor)` of `AggioCad.Lineweights.dll` for the session
- `Monitor.cs`: at each move of the `PointMonitor`, each property as set then
  resolved along the block path, pen and width as `Wide.cs` draws them
- `Box.cs`: a see-through WPF box beside the cursor (swatch and rows), the mouse
  goes through it; Escape (`PreTranslateMessage`) turns the monitor off
- `ROLLOVERTIPS` is 0 while the monitor is on (it covered the box), its value
  kept in `DynalispLineweightMonitorTips` and given back off, at quit or at the
  next start
- `AggioCad.DisplayColors.dll`: `Explain.Shown(ObjectId[], out int)`, the colour,
  called by reflection (no reference between the two plugins)
- Ribbon button and icon, docs EN/FR and DevDocs page

### #113 Fix the lineweights of multileader blocks and during a plot

- Scaled lineweights: the idle check waits during a plot or its preview
  (`BeginPlot` to `EndPlot`) and while a command runs
- Multileader block content: `Context` frame of `MLeader` (layer, block
  colour, content scale counted when the transform lacks it, `Wide.Lack`)
- The overrules are added to the classes `Hatch` (Wide) and `MLeader`
  (Context): `IsApplicable` named them, but only `Curve` and `BlockReference`
  were registered

### #112 Fix leaders, annotative objects and plot preview in Display colors

- Display colors: a `Leader` (its lines ByBlock) drawn in parts by `Parts`
- Display colors: annotative objects, and multileaders, leaders and tables in a
  block or an xref, left to AutoCAD (drawn out of place);
  no regeneration during a plot, its preview or a command
- Display colors, Plot style: objects in a true colour (their own or their
  layer's) keep it

### #101 Show lineweights at their plotted width for the drawing scale

- New host plugin `AggioCad.Lineweights.dll` (`Installer\Lineweights`, .NET 8
  and .NET 10, PackageContents components *Lineweights*): the `DrawableOverrule`
  `Wide` on curves and hatches draws a wide in-memory polyline in `ViewportDraw`
  (lineweight mm in paper units x CANNOSCALE, or x the viewport scale, divided
  by the block scale); native while plotting and out of 2D Wireframe
- `Context` overrule of BlockReference and Dimension: a `[ThreadStatic]` stack
  of the resolved layer, colour, lineweight and plot style (layer 0 floats,
  ByBlock from the insert)
- CTB/STB reader `Installer\Lineweights\Core` (`PlotStyleTable`, `Widths`), 11
  xunit tests, workflow `lineweights.yml`
- Lisp `Agl:ScaledLineweights` (status, `"Apply"`, `"Explain" handle`);
  Assistant read tool `explain_lineweights`
- Setting `DynalispScaledLineweights` (`Object`, `PlotStyle`), popup `slw` of
  the Display window (`Settings.cs`, slot 24 of `Agl:SetApply`, its line in
  `Witness\Kept\Settings.txt`); check `dg:agl-lineweights` in Agl-Diagnostics
- Regenerates only when a width changes (`State.Refresh` when idle), never on
  a switch between the Model tab and a layout

### #100 Show objects in the colour of a mode (Display colors)

- New host plugin `AggioCad.DisplayColors.dll` (`Installer\DisplayColors`, .NET
  8 and .NET 10, PackageContents *DisplayColors*): `Paints` overrule of
  `Entity` sets the traits colour (`Core\Modes.cs`, xunit tests, workflow
  `displaycolors.yml`); Lisp `Agl:DisplayColors` (status, `"Apply"`)
- Setting `DynalispDisplayColors` (`PlotStyle`, `Designator`, `MajorGroup`,
  `Phase`), popup `dcl` (slot 25) and toggle `dcn` (slot 26, non-plotting
  layers kept); colours in `Res\DisplayColors.csv`, edited in
  `Agl-Settings-DisplayColors.xaml`
- `PlotStyle`: the pen of the .ctb/.stb of the layout, read by `PlotStyles.cs`
  of `Installer\Lineweights\Core` (now with `mode_color`, `screen`...)
- `Context` overrule of block references and dimensions resolves layer 0 and
  ByBlock; `Parts` draws Mtexts as copies, multileaders and tables exploded
- State read for the drawing and its xrefs on the main thread when idle, never
  from a draw
- Windows engine: `agl:Win.PickColor` opens the colour window of AutoCAD
- Model space backgrounds Dark gray and Dark blue (`*ec:colors*`)

## 2.3 - 2026-12-14

### #102 Release AggioCad 2.3

- Version 2.3: AppVersion, `## 2.3 - 2026-12-14` in the three CHANGELOGs
- `docs.yml`: the docs website is published from `main` only again

### #111 Fix the HTML and Python errors

- Docs: a stray `</tr>` of the Windows plugin page; the domain of the Lee Mac
  licence escaped, shown on the website
- Python: the functions made in a loop bind their variables (B023), two
  unused imports removed

### #110 Declare the variables the Lisp functions leak

- Check: `Installer/Check/Lisp.py` lists the variables set without being
  declared, `Lisp.txt` those set on purpose for another function
- Lisp: the child commands and workers of DrawingScale, Layer Filter, Layer
  Groups, Make Layers, Layer Transfer and `Agl:load` declare what they set
- Make Layers: `Local>>getMatching` gives back "Yes", so the stack, the
  discipline and the major group are asked

### #108 Give the C# plugins their culture

- Plugins: numbers and dates for files, the Lisp and reports are invariant,
  text compares ordinal (CA1305, CA1307, CA1310), the tests too
- Build: `Installer/Analyzers.globalconfig` makes these rules errors for every
  project of `Installer` (`Directory.Build.props`)

### #109 Fix the other C# warnings that hide a defect

- Plugins: the results of the Win32 calls and `TryParse` are checked or
  discarded with a reason (CA1806), `checked` pointers (CA2020)
- Code: `Assembly.DrawScale` is `PaperScale`, `Start.Measure` is
  `MeasureShown`; SHA1 kept with its reason (CA5350)

### #107 Keep the tags and the ruleset bypass in the Git rules of AggioCad

- Conventions: the plain tags and GitHub Actions pushing to `main` are rules
  of AggioCad, written in its *Git* section, no longer in Aggio-Labs/.github

### #106 Keep the root short: AGENTS.md only, the conventions in Conventions

- Conventions: `CONVENTIONS.md` is now `Conventions/README.md`, every link
  follows it; `CHANGELOG.dev.md` moved to `Installer/Docs`
- AI models: no `CLAUDE.md`, `AGENTS.md` imports `@Conventions/README.md`;
  BuildSite.py removes the `CLAUDE.md` of AggioCad.docs
- Setup: `AGENTS.md` and the settings of the editor and markdownlint left out;
  README: the map of the root up to date

### #105 Follow the shared Markdown convention of Aggio Labs

- Markdown: the convention, its settings and its workflow now live in
  `Aggio-Labs/.github`; `.markdownlint.jsonc` is their copy, `markdown.yml`
  calls the shared workflow (the release notes still checked here)

### #104 Make every Markdown file follow markdownlint

- Markdown: every file passes the latest markdownlint (`.markdownlint.jsonc`),
  wrapped at 80, nested lists indented by 4 for the docs website
- BuildSite.py: the README, `AGENTS.md` and `CLAUDE.md` of AggioCad.docs pass
  too
- Conventions: a Markdown section in `CONVENTIONS.md`; `markdown.yml` checks
  each push

### #103 Group the release notes by kind in a list

- Release notes: `BuildDocs.py --notes` writes them (a heading per kind, a
  bullet per change, pictures 600 px at most); `Build.ps1` calls it
- What's New: Next, 2.2 and 2.1 shortened and grouped, in both languages; What's
  New for Developers tightened
- Docs website: What's New for Developers shows each version larger, under a
  rule, its date apart (`.devnews h2` of docs.css)
- Conventions: VersionsAndUpdates.md (how the notes look, how long an entry is)
- Markdown: the What's New files follow markdownlint (`.markdownlint.jsonc`),
  wrapped at 80; What's New joins the lines of a wrapped bullet

### #97 Add a Developer mode with the AggioDevs tab

- Agl-Settings: Developer section, setting `DynalispDeveloper`
  (`Agl:DeveloperSet`, slot `dev` of `Settings.cs`)
- Ribbon: AggioDevs tab (`AggioDevs.cuix`, from
  `Installer\Ribbon\AggioDevs\Ribbon.csv`), hidden while the mode is off
  (`Developer.cs`)
- TRUSTEDPATHS: the AggioCad folder added when the mode is on
  (`Agl:DeveloperTrust`), never removed
- Agl-Diagnostics: `dg:agl-developer`

### #98 Add AGENTS.md for every AI model

- AGENTS.md: the entry point of every AI model (what the repository is, what to
  read, the checks); CLAUDE.md only imports it
- BuildSite.py writes the AGENTS.md and CLAUDE.md of AggioCad.docs

### #95 Name the product AggioCad in the conventions and old What's New

- Conventions, What's New 1.0 to 2.1 and the Agl-WhatsNew pages: AggioCad is the
  product, DynALisp only the module

### #99 Name the plot styles and templates Agl

- `AggioCad *.ctb` -> `Agl *.ctb` (with their PDFs), `AggioCad ... .dwt` ->
  `Agl ... .dwt`

### #96 Rename the inner names of the host to AggioCad

- .NET plugins: assemblies and namespaces `AggioCad.*` (a window naming
  `DynALisp.Windows` is still read)
- Renamed, the former name still read: look AggioCad Dark, Saved settings,
  profile, project folder, XData `AGGIOCAD`, dictionary `agl-layer`
- Host globals `*dyl:*` -> `*agl:*` (path variables keep a `*dyl:` alias),
  `MAJ:*` -> `*agl:prep*`, window prefix `agl:`

### #92 Separate the AggioCad host from the DynALisp module

- Conventions/Modules.md: what the host and a module are, the host API, the
  manifest, a ribbon tab per module
- `Installer/Check/Boundary.py`: finds the crossings between host and modules
  (102 at the start, 0 at the end, `Boundary.txt`)
- Host API: 32 functions under `Agl:` (`Agl:WinShow`, `Agl:UserFile`...), their
  former names kept as aliases for the user's modules
- Manifests: `Module.csv` of each module (`Agl:ModulesRead`); a module needing a
  later host API is not loaded
- Files: the Apps, Remote, Res and docs of the host move to
  `Contents\Resources`; user copies at the former paths still read
  (`*agl:moved*`)
- Docs: an index for the host and one per module; BuildDocs.py and BuildSite.py
  know the host as the module `AggioCad`
- Names: host functions `Agl:` (206 in the MNL, 47 in the plugins), host
  commands `Agl-*` (301 files, `git mv` first); aliases, Load values and window
  places carried over
- Ribbon: a tab per module (`DynALispModule.cuix`); Layer Transfer moves to the
  host
- `dynalisp.mnl` -> `AggioCad.mnl`, `DynALisp.cuix` -> `AggioCad.cuix` (menu
  group `DYNALISP` and UIDs `RBN_DYL_*` kept); `Agl:MenuLoad` reloads the CUIx
  when missing
- The host speaks AggioCad: messages, Agl-Diagnostics
  (`Pst-DiagnosticsAggioCad`), temporary files, beacon `AGLB.txt`

## 2.2 - 2026-12-10

### #94 Build the setup with the pages checked out in CRLF

- BuildDocs.py: the section of a window shown on its program's page is joined
  with the line end of the page, so `--check` passes on Windows (CRLF checkout)
  as on Linux

### #93 Release AggioCad 2.2

- PackageContents.xml: AppVersion 2.2
- CHANGELOG.md, CHANGELOG.fr.md, CHANGELOG.dev.md: Next becomes 2.2; What's New
  sorted newest first in each kind, the fix of #67 added
- Make Layers (Dyl-LayerMake): a quoted cell of a layer list called
  `Local>>LM:csv-replacequotes`, never defined; now
  `Remote>>LM:csv-replacequotes` of Dyl-Basics
- gileCAD: `Remote>>gc:truncIf` called itself as `Remote>>gc:Trunctf` (a typo of
  the rename)
- Setup: the uninstall also removes `%TEMP%\DynALisp`, where DynALisp 2.1
  downloaded its updates

### #90 Set the default mortar hatch to 2, without a border

- Res\HatchPresets.csv: Mortar (`hp-Mortar`, GENERAL_STIPPLE, metric) at 2
  instead of 6 (`*hp:defaults*` too), `NoBorder` 1
- Res\QuickDraw.csv: the Quick Draw preset Mortar (`qd-Mortar`) without a border
  (`NoBorder` 1)

### #89 Ask before replacing the border with Pick, Select and Replace

- Quick Draw (Dyl-QuickDraw): Pick, Select and Replace never add the border of
  the preset; `Dyl:QuickDrawBorderAsk` asks whether it replaces the existing
  border
- Quick Draw: Yes erases the existing border (`Dyl:QuickDrawBorderOld`,
  `Dyl:QuickDrawBorderRenew`) and draws it again, phased by Auto-phase
- Quick Draw: Pick hatches with the points picked in `-HATCH` itself
  (`Dyl:QuickDrawPick`), not the polylines of `-BOUNDARY`
- Quick Draw: Replace recreates the boundary of each hatch
  (`Dyl:QuickDrawReplaceBorder`, `-HATCHEDIT` recreate Boundary)
- Remote>>Dyl:MaterialHatchAt: outlines kept without border (`mt:keepouts`) stay
  on their layer
- Conventions: Presets And Materials (Pick, Select and Replace and the border)
- Quick Draw, Quick Shape: a layer off or frozen is asked about
  (`Remote>>Dyl:LayerKeyAskHidden`: Yes / No / Phase), not turned on silently
- Theme.xaml (`Dyl.Search`): the caret where the hint starts (Padding applied
  twice), the hint hidden while the box has the caret
- Gallery.cs: the search box has the keyboard focus as the window opens
  (`FocusSearch`); DynALisp.Windows.dll built again (.NET 8 and 10)
- Gallery, Quick Shape tab: each tile shows its shape (`Dyl:QuickShapeGeomSpec`,
  read with ObjectDBX; `G` part of a spec in Hatch.cs)

### #87 Gallery with Quick Draw and Quick Shape tabs, Scale and Sort lists

- Gallery (Dyl-QuickDrawGallery): Scale list; previews made at a probe drawing
  scale (`*mt:drawscaleat*`), rescaled in C# (`HatchTile.DrawScale`)
- Gallery: Quick Draw and Quick Shape tabs, two `dyl:Gallery` in one window
  switched by pills (`tqd`/`tqs`, `Win.VisibleBy`); title AggioCad - Gallery
- Gallery.cs: `DrawOnClick` (a tile clicked draws), `Scale`, `Sort` (Recent,
  Name, Type, in the window itself)
- Quick Shape: presets drawn last kept for the session (`*qs:recent*`,
  `Dyl:QuickShapeRecentAdd`)
- Ribbon: Draw panel down to Gallery and Manager (`IN_GALLERY_MANAGER` of
  `BuildRibbon.py`); AggioCad panel at the left end
- Conventions: Windows (the tabs of the Gallery) and Ribbon (two buttons,
  AggioCad panel first)

### #88 Name the product AggioCad in the docs, switch sets from the column

- Docs pages (User Guide and Developer docs, EN and FR): "DynALisp" as the
  product becomes "AggioCad"; the module and the technical names keep DynALisp
- README, README of AggioCad.docs, What's New: no "formerly DynALisp", no note
  on the name
- Docs website: the User Guide | Developers switch moves from the header to the
  top of the navigation column
- Docs website: What's New moves from the header to the foot of the column,
  above the Licence
- Docs website: the two homes built alike (banner, two buttons, search box,
  modules), no lead text or tiles
- Docs website: README.md becomes the Read me page of the Developer docs
  (`dev/readme.html`)
- Docs website: What's New for Developers, written from `CHANGELOG.dev.md`
  (new), kept by each pull request; 1.1 to 2.1 filled in once from git
- docs.css: page titles smaller (60 px at most, from 88)
- Docs website: the column groups the modules under a Modules section, a
  sub-section each (DynALisp, LeeMac), in both sets
- Conventions: Docs and Versions And Updates say how the column, the homes and
  this file work

### #86 Use the origami ag logo of AggioCad

- Use the origami ag logo of AggioCad from the brand kit

### #85 Read the patterns of AutoCAD Architecture as metric

- Set the default concrete hatch to 2.5
- Read the patterns of AutoCAD Architecture as metric

### #83 Move the last DCL windows to WPF

- Draw the pictures of the windows
- Make the Layer Keys list denser, with small check boxes
- Build the ribbon
- Make the Quick Draw Gallery a main command
- Edit the hatch preset of a gallery tile from its menu
- Escape the count text of Layer Keys
- Add the new windows to What's New
- Document the new actions of a list of rows
- Move the Draw Order window to WPF
- Make the Quick Draw Gallery only draw
- Move the Layer Keys window to WPF
- Move the Quick Select Similar window to WPF
- Move the Data Links window to WPF
- Move the Layer Phases window to WPF
- Move the Object Layer Keys window to WPF

### #84 Set the default hatch presets to a true-to-life scale

- Start a new hatch preset with Adaptive scaling
- Set the default hatch presets to a true-to-life scale

### #78 Count plugin edits and objects added and erased on the Start page

- Draw the pictures of the windows
- Count plugin edits and objects added and erased on the Start page

### #82 Move the reactors to C#

- Draw the pictures of the windows
- List Reactors in CommandClass
- Take the witness of the reactors
- Do Settings sync and the event count in C#
- Do Auto draw order in C#
- Do Auto layer keys and Auto-phase in C#
- Read the data of the reactors in the Core

### #81 Settings window in .NET

- Remove the Lisp code of the Settings window
- Show the Settings window in .NET
- Read back and write the settings in the Core
- Put the witness zip on the clipboard
- Take the witness of the settings
- Read the settings of Dyl-Settings in the core

### #80 Remove the Lisp of the Manager windows

- Remove the Lisp of the Manager windows

### #79 Quick Draw window in .NET

- Remove the Lisp of the Quick Draw window
- Take the witness of the Quick Draw window
- Draw the pictures of the windows
- Witness the Quick Draw window (section qdtab)
- Show the Quick Draw window in .NET
- Make the data of the Quick Draw window in the Core

### #77 Use the AggioCad banner and logo from the brand kit

- Remove the DynALisp banner, replaced by the AggioCad one
- Use the AggioCad banner and logo from the Aggio Labs brand kit

### #75 Never rewrite a user's file of a newer format

- Add the conventions of kept files and up-to-date branches
- Never rewrite a user's file of a newer format

### #76 Rename DynALisp to AggioCad in the README and the docs website

- Name the docs website AggioCad
- Rename DynALisp to AggioCad in the README

### #74 Locked tab band and project colours

- Give each project a colour of its own, kept on this computer
- Put the file tab band before the padlock of a locked drawing

### #73 Start page active time in five measures

- Draw the pictures of the windows
- Group the time of the drawings by sheet set or project
- Count the edits of the session only once saved
- Show five measures of the time on the Start page
- Count the active time when the Start tab stays behind a drawing

### #72 What's New sorted by kind

- Add a What's New tab to the header of the docs website
- Draw the pictures of the windows
- Check the kind of each change and tell new features the most
- Start What's New with a list of its changes
- Show one version in What's New, every version in the docs
- Show the new wording in the picture of What's New
- Rewrite What's New to tell what each change brings
- Make the headings of What's New stand out
- Remove the Open Docs links and button of What's New
- Show the pictures of What's New at their true size
- Show the three kinds in the picture of What's New
- Sort What's New by kind and keep only telling pictures
- Show the changes of What's New by kind

### #70 Quick Shape window in .NET

- Draw the pictures of the windows
- Build the ribbon
- Remove the Lisp of the Quick Shape window
- Take the witness of the Quick Shape window again
- Witness the Quick Shape window (section qstab)
- Show the Quick Shape window in .NET (Dyl:ShapeWindow)
- Read the Quick Shape presets and make its window in the core
- Fix the names an alias cannot take in the preset windows

### #71 DynALisp becomes AggioCad

- Draw the pictures of the windows
- Build the ribbon
- Describe AggioCad and its DynALisp module
- Show AggioCad in the windows and messages of the core
- Name the ribbon tab and its core panel AggioCad
- Name the product and its setup AggioCad
- Rename the setup script to AggioCad.iss
- Point to the Aggio-Labs repositories of AggioCad

### #69 The Assistant leaves DynALisp

- Build the ribbon
- Say that DynALisp has no command of the Assistant
- Keep only the extension dynalisp of the Assistant
- Remove Dyl-Assistant and Text Fix from DynALisp
- Move the Assistant pages to Plugins as AssistantExtension
- Write down that the Assistant is a plugin of its own
- Say in the docs that the Assistant is installed on its own
- Point Dyl-Assistant and Text Fix to the Aggio Labs Assistant
- Drop the Assistant from PackageContents.xml and .gitignore
- Remove the Assistant plugin, now Aggio Labs Assistant for AutoCAD

### #68 Redesign the docs website

- Add the new docs website to What's New
- Draw the pictures of the windows
- Show the commands and default aliases apart in the docs
- Give every docs page the new frame and style
- Give the light docs website the colours of the light windows
- Draw the docs pictures in the light theme too
- Move Works With under How To Use
- Show related tools and windows on each docs page
- Keep the docs pictures short and inside the column
- Write the logo as plain paths, to edit it by hand
- Draw the new logo of DynALisp
- Set a section picture on the window background
- Describe the Quick Draw window section by section
- Draw the docs pictures without the title bar, section by section

### #66 Start the WPF queue again when it stops, and find the colour part that freezes

- Add the frozen ribbon fix to What's New
- Start the WPF queue again when a message loop takes its message
- Turn a part of the colours off from the recording badge

### #67 Give the selection back after auto draw order

- Give the selection back after auto draw order finds the objects

### #65 Converted area and length in the Properties palette

- Draw the pictures of the windows
- Let the converted values be clicked and copied
- Add Converted units to the Properties palette

### #64 The Assistant as a core and an AutoCAD plugin

- Give the tools of an extension their input as Lisp text
- Draw the pictures of the windows
- Split the Assistant into a core and an AutoCAD plugin
- Rename the instructions of the Assistant to Extension.txt
- Move the Assistant sources into Core and AutoCAD folders

### #62 Shorter docs, DynALisp Dark and new looks

- Add the looks and the shorter docs to What's New
- Write down the short user guide and the looks in the conventions
- Drop the technical rows of the program tables
- Shorten the docs index of the Dynalisp module
- Shorten the user guide of the simulation, the revisions and Layer Naming
- Keep the hatch settings anchor of Hatch Presets
- Shorten the user guide of the assemblies, hatch presets and materials
- Shorten the user guide of Quick Draw
- Shorten the user guide of the drawing windows
- Shorten the user guide of the layer tools
- Shorten the user guide of the utilities
- Draw the pictures of the windows
- Add the Blueprint, Forest, Ember and Plum looks; darken Midnight
- Shorten the user guide of the setup, output, cleaning and navigation tools
- Shorten the user guide of the core and the plugins
- Build the ribbon
- Show the docs pictures at true size, in DynALisp Dark only
- Rename the interface looks: DynALisp Dark and Midnight

## 2.1 - 2026-11-27

### #61 DynALisp 2.1

- Raise the version to 2.1
- Add DIAG-RECORD to What's New

### #60 Previews and tasks of the Start page

- Draw the pictures of the windows
- Keep the tasks of the Start page in the user's folder
- Fill the frames of the Start page with every picture
- Add the Start page to What's New
- Let the user choose the preview of a drawing of the Start page

### #59 The Hatch Presets and Materials tabs in .NET

- Draw the pictures of the windows
- Remove the Lisp window code of the Hatch Presets and Materials
- Retake the witness with the Hatch Presets and Materials tabs
- Document the Hatch Presets and Materials tabs in .NET
- Show the Hatch Presets and Materials tabs in .NET
- Rename AsmPresets.cs to PresetTabs.cs
- Add the data of the Hatch Presets and Materials tabs to the Core

### #56 The Start page of DynALisp

- Draw the pictures of the windows
- Build the ribbon
- Show the sheet set or project of each drawing of the Start page
- Show the sheet sets of Recent by their title
- Set the middle column to 900 pixels, the graph filling it
- Widen the middle column of the Start page to 1000 pixels
- Show the days of a card on click, open it on double click
- Let the user pick the columns of Pinned and Recent
- Wrap the long titles of the Start page on a second line
- Show no active time on the pinned cards of the Start page
- Drop the red problems line from the foot of the Start page
- Widen the side columns of the Start page, off the edges
- Keep the middle column of the Start page at 800 pixels
- Anchor the side columns of the Start page to the edges of the tab
- Document the three columns, the tasks and Report a problem
- Lay the Start page out in three centered columns
- Give the diagnostics report to Report a problem of the Start page
- Keep the empty notes of the Start page out of its layout
- Add pins and active time to the Start page
- Name the teal button style Dyl.AccentButton
- Add the Start page of DynALisp

### #57 Make What's New speak to the users

- Draw the pictures of the windows
- Make What's New speak to the users
- Show pictures and links in the lists of the windows

### #58 Diagnostics of the lag and DIAG-RECORD

- Build the ribbon
- Keep the semicolon out of the description of Diagnostics Record
- Record in the background for a bug that comes and goes
- Turn each part of the colours off for a whole session
- Turn the parts of the ribbon plugin off one by one for a test
- Draw the band of a file tab again only when it changed
- Follow the mouse cursor in the reactor events test
- Time the work of the plugins in the reactor events test

### #55 Add Reopen sheet sets

- Find the sheet sets of the palette by their sheet set object
- Remember only the sheet sets the palette shows
- Write what the plugin finds of the Sheet Set Manager palette
- Call the sheet set manager through its type library
- Draw the pictures of the windows
- Add Reopen sheet sets

### #54 Show the Assembly Presets tab in .NET

- Draw the pictures of the windows
- Name the C# of the Assembly Presets in the docs left
- Remove the Lisp window code of the Assembly Presets
- Retake the witness with the Assembly Presets window
- Open the witness window from a preset on a case without assemblies
- Say where the witness of the Assembly Presets tab stops
- Fix the witness of the Assembly Presets tab on a case without rows
- Document the Assembly Presets window in .NET
- Keep the assemblies read for each factor
- Show the Assembly Presets window from .NET
- Make the Assembly Presets window in the Core
- Witness the values and the edits of the Assembly Presets window

### #53 An Interface section in Dyl-Diagnostics for the colour diagnostics

- Build the ribbon
- Add the Interface section to Dyl-Diagnostics

### #51 Give the Assembly Presets window its data from the Core

- Read materials of the group Section in the Core
- Time the calls to the Core of the Assembly Presets window
- Read the assemblies of the window through the Core
- Retake the witness with the sections asmwin
- Give the Assembly Presets window its data from the Core

### #50 One Interface setting for the colours of AutoCAD

- Cover AutoCAD while the interface takes its colours at startup
- Wait for the ribbon theme again: a copy draws the toolbar light
- Copy the frozen ribbon theme part by part at startup
- Wait for the ribbon theme instead of rebuilding it
- Copy the frozen ribbon theme into its own type at startup
- Apply the interface colours on a timer while AutoCAD starts
- Check the interface colours every 100 ms while AutoCAD settles
- Give CAcColorTheme to the native themes automatically
- Push the current CAcColorTheme to the native themes by hand
- Report the copies of the colour table of CAcColorTheme
- Draw the pictures of the windows
- Show the DynALisp windows in neutral greys under DynALisp Neutral
- Recolour the C++ colour themes of the title bar and native lists
- Report the colour themes of AutoCAD in C++
- Recolour the shapes of the tabs, not their Background
- Recolour the file and layout tabs as AutoCAD sets them
- Find the file tab themes, make the themes current as copies
- Colour the file tabs and title bar, report what stays blue
- Make Display one Interface setting with backgrounds as overrides
- Add DynALisp Neutral, a darker neutral grey look

### #52 Colour the file tabs by project or sheet set

- Show the file tab band always, slanted left of the title
- Draw the pictures of the windows
- Colour the file tabs by project or sheet set

### #49 What Quick Draw shows of each assembly, made by DynALisp.Core

- Retake the witness with the case shows
- Make in the Core what Quick Draw shows of each assembly

### #48 Read the materials and hatch presets in the Core

- Take the witness of the materials, never change a row read
- Read the materials and hatch presets in the Core

### #47 Read the assemblies in the .NET core, add Pst-DiagnosticsWitness

- Say in the Core docs how distof and rtos work
- Take the witness of the assemblies, read and write numbers as AutoCAD
- Give the rows of the core, not T, to Quick Draw
- Build the ribbon
- Read the assemblies in the .NET core
- Add Pst-DiagnosticsWitness

### #46 Take the witness again with the short descriptions

- Take the witness again with the short descriptions

### #44 Ribbon, palettes, Properties and Start page colours

- Document the Start page and the native colours set together
- Run the Start page script every 150 ms, on a timer
- Run the colour script in the browsers of AcWebView
- Report what AcWebView and AppHomeInterop give for the Start page
- Try the colours of DynALisp on the Start page
- Apply the colours as the plugin loads, before the palettes show
- Set the colours of a native theme with one notification
- Give up a theme AutoCAD keeps setting again, and report it
- Filter each native theme once, by the names known
- Search every native theme name, and report them
- Put the native palettes (Properties) in the colours of DynALisp
- Draw the pictures of the windows
- Add the palettes in the colours of DynALisp (experiment)
- Add the ribbon in the colours of DynALisp (experiment)

### #45 List the assemblies once each, their variants picked under Layers

- Draw the pictures of the windows
- Call them assemblies, with short descriptions
- Take the witness again with the families of assemblies
- Document the families of assemblies
- List the assemblies by family, their variants picked under Layers
- Give the assemblies their family and its short description

### #40 Show every window only once it is drawn (no white Manager, no tab flicker)

- Draw the pictures of the windows
- Show every window only once it is drawn
- Keep the Manager hidden until drawn when it opens too
- Show the next tab once its layout has settled
- Show the next tab of the Manager once it is drawn

### #43 Display settings: layouts, theme and DynALisp dark

- Draw the pictures of the windows
- Darken DynALisp model space and set the background around the paper
- Add layouts, theme and DynALisp dark to Display settings

### #42 DynALisp.Core: the presets, groups and aliases in C#

- Add the first witness of the Lisp and sort aliases as acad_strlsort
- Check the presets of the core against witness files of the Lisp
- Add the presets, groups and aliases to DynALisp.Core.Data

### #41 Rewrite the README for programmers and power users

- Rewrite the README for programmers and power users

### #39 DynALisp.Core: read the Startup Suite and the aliases

- Read the Startup Suite once for the tabs of the Manager
- Time the rest of the Quick Draw tab of the Manager
- Give the Startup Suite to the Lisp faster
- Read the Startup Suite and the aliases with DynALisp.Core

### #38 DynALisp.Core: read the data files once per session

- Keep the assemblies read by Quick Draw for the session
- Keep the assemblies shown by Quick Draw for the session
- Time each step of the Manager for Dyl-Diagnostics
- Read and write the data files through DynALisp.Core
- Add DynALisp.Core: the data files read once per session

## 2.0 - 2026-11-25

### #37 DynALisp 2.0 for AutoCAD 2025 and later

- Leave the time What's new stays open out of the startup time
- Define the language before the startup shows What's new
- Raise the version to 2.0
- Need AutoCAD 2025 or later
- Draw the pictures of the windows
- Build the plugins for .NET 8 and .NET 10, not .NET Framework

### #34 Keep the Manager one window, and make its tabs fast

- Speed up opening and changing tabs of the Manager
- Keep one size and place for every tab of the Manager

### #35 A core of conventions and topic files

- Batch changes and try them once before a merge
- Split CONVENTIONS.md into a core and topic files

### #33 Start a drawing in 0.4 s

- Undefine the output commands once per session, not per drawing
- Index again only the Apps files changed since the index
- Time the Startup Suite index apart from the commands
- Time each step of the startup for the diagnostics
- Give 2D Projection its own Lee Mac subfunctions
- Read a missing value of Dyl:ClaudeInfo as empty
- Load the LeeMac and gileCAD libraries on demand

### #32 The Drafting hatch previews at 1:1

- Draw the pictures of the windows
- Draw every Drafting hatch preview at the same 1:1 scale

### #31 Draw while the Manager is open

- Make the Manager modeless so the user can draw while it is open

### #30 The rows sent to preset windows fix

- Send the rows to preset windows, not the presets

### #29 The Manager speed fix and SAVE / SAVEAS kept working

- Keep SAVE and SAVEAS working when the startup or a prep step fails
- Make the Manager tabs fast: save only what changed

### #28 The Assembly Presets tab fix and the Manager kept open

- Keep the Manager window open between two tabs
- Open the Assembly Presets tab of the Manager

### #25 The simulation: heat, vapour, condensation and monthly balance

- Build the ribbon
- Draw the pictures of the windows
- Widen the Simulation window for the Monthly button
- Add the monthly balance of ISO 13788 to Dyl-Simulation
- Add Keep and Report to Dyl-Simulation
- Add the vapour and the condensation to the simulation
- Add the vapour permeability and permeance of the materials
- Give the default exterior climate the Montreal design temperature
- Give the default interior climate its sourced values
- Add Play and Probe to Dyl-Simulation
- Show the temperatures of a simulation zone
- Add the steady heat solver of the simulation

### #24 The Assistant: read the drawing, change it, materials, AutoLISP

- Draw the pictures of the windows
- Build the ribbon
- Give the Assistant the materials, Quick Draw, AutoLISP and resume
- Put the tools that ask Claude in an Assistant panel of the ribbon
- Refuse the commands that write or bring in files in run_command
- Give the Assistant the tools of the drawing

### #27 The Manager: the preset windows as tabs of one window

- Draw the pictures of the windows
- Show the shape in the picture of the Quick Shape window
- Build the ribbon
- Move the Quick Shape window to WPF, a tab of the Manager
- Add the Manager: the preset windows as tabs of one window

### #26 Assembly Presets fit through Claude Code

- Draw the pictures of the windows
- Let the three columns of Assembly Presets get narrower
- Fit the Assembly Presets window to the screen

### #23 Text Fix through Claude Code

- Build the ribbon
- Send Text Fix through Claude Code
- Rename Claude Text Fix to Text Fix

### Hatch Presets window in WPF

- Draw the pictures of the windows
- Build DynALisp.Windows.dll for the Hatch Presets window
- Move the Hatch Presets window to WPF

### Dyl-Simulation

- Draw the pictures of the windows
- Build the ribbon
- Add Dyl-Simulation: simulation zones, climates and checks
- Add the DynALisp.Simulation plugin
- Add the simulation calculation library and its tests

### Windows fitted to the screen and resizable

- Fit: a bar under a content wider than the room the other bar leaves
- Draw the pictures of the windows
- Fit: again while the content does not fit, back when a list holds no room
- Trace the fit of a window in Shots -fit -trace
- Fit: measure the content again, share what lists at their least leave
- Document the size, resizing and place of the windows
- Fit the windows to the screen and let them be resized

### #21 Assistant palette and Dyl:ClaudeRun

- Build the ribbon
- Check and uninstall the Assistant
- Add Dyl-Assistant
- Add the Assistant plugin

### Material Assign, Match and Show

- Draw the pictures of the windows
- Build the ribbon
- Add Material Assign, Match and Show
- Write the material on the hatches it is made of

### Code assemblies with fire and sound ratings

- Update the code assemblies to NBC 2020
- Add the Gypsum Concrete and Steel Deck materials
- Draw the pictures of the windows
- Ship the assemblies of the code with fire and sound ratings
- Add the materials of the code assemblies

### Claude Text Fix argument fix

- Fix "too few arguments" in Claude Text Fix

### The WPF windows into main

- Open the Quick Draw window with presets without assembly
- Fix the kind of the material groups
- Draw the pictures of the windows
- Select the item given by its index in all the items of a list
- Keep the item picked when a search still lists it
- Move the Revisions windows to WPF
- Keep the description of Dyl-Dictionary above its command
- Add the WPF Dictionary window
- Add the WPF System Variables windows
- Move the System Variables windows to WPF
- Show every core command in the Info window
- Move Info, User Files and the child picker to WPF
- Line up the Module and Group columns of the Startup Suite
- Align the columns of the Startup Suite list
- Move the Startup Suite window to WPF

### Make Layers and Batch Insert fixes

- Fix Batch Insert
- Fix Make Layers

### Commits on main

- Build the ribbon
- Open the Quick Draw window with presets without assembly
- Fix the kind of the material groups
- List the windows of Quick Draw in the docs index
- Draw the pictures of the windows
- Lighten the checkbox columns of the layers
- Draw the pictures of the windows
- Treat every layer without a framing as continuous
- Draw the pictures of the windows
- Break the Load-bearing heading and list the ratio last
- Draw the pictures of the windows
- Order the totals under the layers and line up their headings
- Draw the pictures of the windows
- Escape the summaries that start with a token
- Add load-bearing, framing and code checks to assembly layers
- Draw the pictures of the windows
- Show the thermal resistance and the mass of each layer
- Open the docs of the output prep window on its page
- Draw the pictures of the windows
- Give the materials groups of their own
- Draw the pictures of the windows
- Add the thermal resistance and the mass of an assembly
- Draw the pictures of the windows
- Draw the Cut or the Surface of a material per preset
- Draw the pictures of the windows
- Fix review findings of the hatch presets branch
- Add the materials of the Novoclimat table
- Draw the pictures of the windows
- Give the insulation materials their thermal conductivity
- Say how the Cut list of the Materials window shows its items
- Draw the pictures of the windows
- Add the WPF Materials window and the insulation materials
- Add the Hatch Presets window and its command
- Keep the example Modular Brick a custom hatch preset
- Split the materials from their hatch presets
- Draw the pictures of the windows
- Shorten the labels of the Output Prep window
- Fix empty preset tables and the lists of assembly layers
- Fix the review findings of the Quick Draw windows
- Fix the review findings of the assembly lines
- Draw the pictures of the windows
- Group the materials of assemblies and give them their lines
- Filter lists by group and open sub-windows on presets
- Draw the pictures of the windows
- Hatch the layers of an assembly with a material
- Draw the pictures of the windows
- Put the material back in the Quick Draw window
- Draw the pictures of the windows
- Pull before pushing the window pictures again
- Pick the material in the Hatch Settings window
- Name hatch presets materials in the windows and docs
- Build the ribbon in a workflow
- Rename Hatch Presets to Materials
- Draw the pictures of the windows
- Add Has a hatch to Quick Draw and its assembly layers
- Draw the pictures of the windows
- End the preset list of Quick Draw with the Parameters box
- Draw the pictures of the windows
- Lay the Preview and Parameters of Quick Draw across the window
- Draw the pictures of the windows
- Draw a greyed-out switch as turned off
- Draw the pictures of the windows
- Move the border of Quick Draw into a Border Settings window
- Draw the pictures of the windows
- Put the preview of Assembly Presets after its parameters
- Draw the pictures of the windows
- Centre the preview of Assembly Presets under its parameters
- Draw the pictures of the windows
- Stretch the name of Assembly Presets over the window
- Draw the pictures of the windows
- Put the preview of Assembly Presets above its parameters
- Draw the pictures of the windows
- Give the layers of Assembly Presets their width back
- Draw the pictures of the windows
- Widen the assembly list of the Assembly Presets window
- Draw the pictures of the windows
- Set the selection mode of a list of rows at once
- Make the assemblies presets of their own
- Draw the pictures of the windows
- Edit the rows of the preset shown in a preset window
- Rename the Assembly Layers window Assembly Presets
- Draw the pictures of the windows
- Make the justification the line of the whole band
- Draw the line of an assembly in its preview
- Document the Preview section and per-layer justification
- Draw the pictures of the windows
- Rework the Quick Draw window: Preview section, Assembly
- Outline previews with a border, turn layer ends on their line
- Draw the pictures of the windows
- Hatch the preview of an assembly in pieces
- Draw the pictures of the windows
- Give each layer of an assembly its own band and border
- Open a window on the rows selected and preview an assembly
- Draw the pictures of the windows
- Sum up the band settings under their checkbox
- Draw the pictures of the windows
- Add Custom band settings to the Quick Draw window
- Draw the pictures of the windows
- Merge the Ends and Corners windows into Band Settings
- Rename the Ends and Corners page to Band Settings
- Draw the pictures of the windows
- Sketch the ends and corners picked in their windows
- Draw the pictures of the windows
- Show the new row while no row is selected in a list of rows
- Widen Assembly Layers and Preset Groups so their buttons fit
- Document the Quick Draw sub-windows in WPF
- Draw the pictures of the windows
- Move the sub-windows of Quick Draw to WPF
- Add lists of rows edited in a window to the windows plugin
- Rename the Draw With section of Quick Draw to Default Method
- Draw the pictures of the windows
- Fit the method pills of the gallery in its width
- Document the kinds and the methods of the Quick Draw Gallery
- Draw the pictures of the windows
- Pick a preset and its method in the Quick Draw Gallery
- Draw the pictures of the windows
- Document the pills and Recent of the Quick Draw Gallery
- Add the group pills and Recent to the Quick Draw Gallery
- Draw the pictures of the windows
- Document the Quick Draw window in WPF
- Widen the border override boxes of Quick Draw
- Draw the pictures of the windows
- Show the Quick Draw window in WPF
- Add the preset editor to the windows plugin
- Draw the pictures of the windows
- Bring the Settings docs up to the new windows
- Draw the pictures of the windows
- Zoom the hatch previews on the spacing of their lines
- Draw the pictures of the windows
- Move the Quick Draw Gallery to a WPF window
- Add the Drafting and Model types of the hatch presets
- Draw the pictures of the windows
- Give the windows switches and borderless cards
- Draw the pictures of the windows
- Give the windows the colours of the theme of AutoCAD
- Draw the pictures of the windows
- Document the windows plugin and its convention
- Fix the theme of the windows: one key for two resources
- Add Shots, the pictures of the windows drawn without AutoCAD
- Show the Settings window with DynALisp.Windows
- Add DynALisp.Windows, the plugin that shows WPF windows
- Publish the docs on every push, temporarily
- Push each commit as the work goes
- Add a search box to the User Guide home

## 1.1 - 2026-11-20 (and earlier)

### Docs website, User Guide and Developer docs

- Rewrite the Core, Plugins and Conventions docs in both sets
- Rewrite the Utilities docs in both sets
- Rewrite the Draw docs in both sets
- Rewrite the other Layer docs in both sets
- Rewrite eight Layer docs in both sets
- Point the French pages to the French Revisions page
- Rewrite the Output docs in both sets
- Rewrite the Setup docs in both sets
- Rewrite the Navigate and Troubleshooting docs in both sets
- Rewrite the Cleaning docs in both sets
- Add the two doc sets to the conventions and the README
- Rewrite Layer Phase as the model of both doc sets
- Split the docs into the User Guide and the Developer docs
- Lead a page without a twin to its module index in the other set
- Build the docs website in two sets
- Keep old pages on the docs website, check the page list
- Fix the docs buttons found by the review
- Open the docs on the website, leave them out of the setup
- Build and publish the docs website
- Credit Lee Mac on every page of the LeeMac docs

### Saving and numbering of the Revisions window

- Move the Revisions windows to Res\Dyl-Revisions.dcl
- Fix saving and numbering of the Revisions window

### Ribbon in the language of AutoCAD

- Rebuild DynALisp.Ribbon.dll
- Say the phases follow the language of AutoCAD
- Keep the ribbon in the language of AutoCAD

### Revisions of a project

- Update the sheets of a project when they open
- Add Revisions

### English and French docs, Language setting

- Translate the Draw docs pages to French
- Point the French docs to the new Layer pages
- Translate the remaining Layer docs pages to French
- Translate nine Layer docs pages to French
- Translate the Utilities docs pages to French
- Translate the Setup docs pages to French
- Translate the Navigate, Output and Troubleshooting docs pages to French
- Translate the Cleaning docs pages to French
- Show the phase names in the language of DynALisp
- Fix the build of the quoted CSV reader of the ribbon plugin
- Add French descriptions to the AEC lists of Layer Transfer
- Fix the review findings of the ribbon translation
- Show the phases of the ribbon in the language of DynALisp
- Add the French descriptions of the phases to Phase.csv
- Note that the plugins may load after the MNL
- Read the ribbon language in the plugin when it loads
- Find the ribbon items to translate by macro and label too
- Show the ribbon in the language of DynALisp
- Add the Language of DynALisp to Dyl-Settings
- Translate the index and the DynALisp section of the docs to French
- Add the EN | FR switch and the docs language
- Draw the pictures of the Ribbon docs page with BuildRibbon
- Fix the Layer Keys link of the Assembly Layers page
- Split the docs index into DynALisp and Apps sections
- Update the links to the Layer Naming page
- Move the Layer Naming docs page to Docs\Conventions

### Clean startup

- Add Clean startup: keep only the useful startup lines

### Diagnostics

- Rename the DO and CL aliases, drop the LISP Styler leftovers
- Refuse acad.pgp alias names and fix the alias checks
- Add Diagnostics
- Keep the startup's errors and times for the diagnostics

### Live ribbon drop-downs

- Change the ribbon only at idle time, never in a loop
- Rename Layers to Drawing Behaviors, move layer tools to Layer Tools
- Move Layer Transfer to a panel of its own: Transfer, Manager
- Show Select replacement... in the empty To drop-down
- Act only on drop-down picks of the user, match transfer widths
- Group Layer Transfer with its Manager between dividing lines
- Give the Layer Transfer drop-downs 1.5 times the phase width
- Run Layer Transfer from its button, add labels and a Manager button
- Add Field, From and To drop-downs for Layer Transfer
- Fit the phase drop-downs to their longest item
- Add live Auto-phase and Phase drop-downs to the ribbon

### Hatch preset from hatch

- Rebuild a missing pattern when a hatch is picked
- Add Pick hatch to the Hatch Presets window

### Reactor command depth

- Reset the reactors' command count at each top-level command

### Commits on main

- Raise the version to 1.1
- Call AutoCAD commands by their international names
- Add isopropylique and other alcohols and solvents to the dictionary
- Add the Layer Naming docs page
- Add multifonctionnel and geolocalisation to the French dictionary
- Add -abilite nouns and courriel to the French dictionary
- Add modeling and parametric terms to the French dictionary
- Add prefixes and online terms to the French dictionary
- Watch added objects only during commands in every reactor
- Add French dictionary words
- Watch added objects only during commands (auto-phase freeze)
- List every group in the Quick Draw Gallery, also the empty ones
- Keep the Quick Draw Gallery open on its last and first pages
- Add the Git conventions
- Hatch presets, preset groups, ribbon and PascalCase names
- Ignore AutoCAD temporary and backup files
- Publish releases to the public DynALisp.release repository
- DynALisp 1.0
