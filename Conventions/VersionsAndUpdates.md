# Versions And Updates

The Versions And Updates conventions of AggioCad, part of the [AggioCad
Conventions](../CONVENTIONS.md): read before changing the version, a release,
the setup or the uninstall, or a .NET plugin. When a new convention of this
topic is agreed, add it here, with the reason for it.

- The version of AggioCad is the `AppVersion` of `PackageContents.xml`, and only
  there: Agl-Info, the setup and the release all read it. Its `ProductCode`
  never changes.
- Each version has its section at the top of `CHANGELOG.md`, **What's New**: a
  `## <version> - <date>` heading, then each change for the users as a
  `### <kind>: <title>`, a line or two on what they can do now and where to find
  it, short and plain: a `New` says what it lets them do and where to turn it on
  (one or two sentences), a `Change` what it is for (one), a `Fix` names what
  was wrong in its title and adds one short sentence at most; what goes together
  is grouped in one entry (a window and what came with it), and an entry tells
  its purpose, never every option or button, for a reader who does not know how
  it worked before; a way to track a bug down (`DIAG-RECORD`) is a `Fix` (a line
  starting with a dash and a space a bullet) and at most one picture
  `![<what it shows>](<path>)`, its path from the root of the repository (a
  picture of the `Docs` of a module); no link to the docs (What's New has no
  Open Docs, neither for a change nor for the window); plain ASCII. It speaks to
  users only, never of how the code changed (a refactoring, a PR, a plugin
  rebuilt, a convention): that is the history of git. A change that users see
  adds its entry to the `## Next` section when it is merged (a git clone shows
  it), in `CHANGELOG.md` and in its French copy `CHANGELOG.fr.md` (UTF-8, the
  same versions, the same pictures); raising `AppVersion` turns `## Next` into
  its section, in both files, in the same change. Agl-Info shows **one version**
  at a time, in the language of AggioCad (a version its copy lacks in English):
  the version installed (*What's new*, and `## Next` in a git clone), the latest
  release (before an update) or the version just installed (after it); a list of
  the titles of its changes opens it, each title clicked bringing its change to
  the top (`agl:Win.Jump`); its *All releases* opens the page of the docs of the
  window, `Docs\Core\Agl-WhatsNew.htm` (and its French copy), which lists every
  version released, written by `BuildDocs.py` from the two files
  (`<!-- dyl:releases -->`, never `## Next`, `--check` failing while it is not
  up to date). It shows each picture from this computer (its `-light` copy in
  the light theme of AutoCAD) or the docs website, at its true size (its pixels
  at its dpi, the docs drawing them at 192 dpi), never enlarged and made smaller
  to fit the window (`Agl:InfoNotes`, `Cell.Picture`); the release attaches both
  files and takes the section of its version as notes (`BuildDocs.py --notes`,
  run by `Installer\Build.ps1`): a `## New features`, `## Changes` or
  `## Bug fixes` heading per kind, then one bullet per change, its title in bold
  and its text after it, never a heading per change nor its kind repeated on
  each line, its picture from the docs website at its true size, 600 px wide at
  most (an `<img>` with its width, never a Markdown picture, which GitHub
  stretches to the column), each bullet on one line (GitHub shows each line end
  of a release as a line break): the notes turn off these rules of markdownlint
  in their first line (MD013, MD033, MD041), which GitHub does not show.
    - It is **written to be read**, as news for the user, not as a description
      of a setting: its title says what they gain (*Read areas and lengths in
      the unit you need*, not *Converted units*), its first sentence the gain in
      plain words and what they can do now, then where to find it or turn it on
      (*Agl-Settings > Overrides > Converted units*), two or three sentences in
      all; a fix says what went wrong and that it no longer does. The French
      copy is written the same way, not translated word for word.
    - Its **kind** is `New` (a tool, a window, a setting or an option that did
      not exist), `Change` (what already existed works, looks or is named
      otherwise, faster included) or `Fix` (what did not work as it should now
      does), `Nouveau`, `Modification` or `Correction` in the French copy, the
      changes of a version in that order (each kind in the order they were
      merged, newest first). What's New shows them under *New features*,
      *Changes* and *Bug fixes* (`Agl:InfoKind`, `Agl:InfoByKind`), and
      Agl-Diagnostics notes a change without its kind. A change that is both (a
      new option of a tool that was fixed) takes the kind of what the user
      notices first, and a fix too small to say more than its title is a title
      alone (`### Fix: Make Layers works again`).
    - A **picture** only when it shows what its text cannot say as well: a new
      window, a new tool at work, a new look of AutoCAD. Never the window of a
      setting that turns it on, a window whose change it does not show (one new
      list in a large window) or a picture already shown by another change; most
      changes, and nearly every fix, have none.
- `CHANGELOG.dev.md` is **What's New for Developers**, the What's New of the
  Developer docs (`dev/whats-new.html`, written by `BuildSite.py`), in English:
  every pull request adds its `### #<number> <title>` section at the top of its
  `## Next` when it is merged, with a bullet for each change (the part it
  touches, then what changed, in a few words: one short bullet, the main names
  only, a handful of lines per pull request, the details left to the pull
  request and git), user-visible or not; a commit made on `main` directly goes
  under `### Commits on main`. A release renames `## Next` to
  `## <version> - <date>` in it as in `CHANGELOG.md`. It is written by hand,
  never generated from git: the versions up to 2.1 were filled in once from the
  history of git.
- A release is a `v<version>` tag pushed to the source repository
  (`AggioCad.bundle`, private): the release workflow builds the setup
  (`Installer\Build.ps1`) and publishes the release to the public releases
  repository (`AggioCad`, `*agl:relrepo*`), with the setup and `CHANGELOG.md` as
  files and its changelog section as notes. Users, the setup and Agl-Info only
  ever link to the releases repository; only git clones use the source one.
- **1.x and 2.0**: version 2.0 and later run in AutoCAD 2025 and later only
  (every component of `PackageContents.xml` has `SeriesMin="R25.0"` or later,
  the setup refuses a computer without such an AutoCAD); 1.x, the last version
  for AutoCAD 2015 to 2024, lives on the branch `release/1.x` (made from `main`
  on 2026-11-25), which gets fixes only, released as `v1.<n>` tags of that
  branch. 1.x offers an AutoCAD older than 2025 the newest 1.x release only
  (`Dyl:InfoLatestOf` of Agl-Info), never a version it cannot run. A fix that
  both need is made on `main` and copied to `release/1.x` (`git cherry-pick`),
  never the other way: `main` is the version that goes on.
- AggioCad is installed with the setup or as a git clone. The setup installs
  only the files git knows (never `User`, `MyTools`, the dev files or the `Docs`
  and `DevDocs` folders of the modules, which open on the docs website), removes
  the shipped folders before copying the new ones, waits for AutoCAD to close,
  and never installs over a git clone. A git clone is updated with `git pull`.
- The uninstall is **clean**: it offers to save the settings first (see [User
  Files](../CONVENTIONS.md#user-files)), then removes the whole folder and
  everything AggioCad added outside it (the `Dynalisp*` user settings, the
  AggioCad profile (and the DynALisp one, its name before AggioCad), the paths
  into the folder in the AutoCAD profiles). Anything new that AggioCad adds
  outside its folder must be removed by the uninstall too (`CleanProduct` in
  `Installer\AggioCad.iss`).
- A .NET plugin (the clean startup, `Installer\Startup`; the windows,
  `Installer\Windows`...) is one project built twice and committed: for .NET 8
  with the references of AutoCAD 2025 (`Contents\Resources\<Name>.dll`, AutoCAD
  2025 and 2026, `SeriesMin="R25.0"` `SeriesMax="R25.1"`) and for .NET 10 with
  the references of AutoCAD 2027 (`Contents\Resources\Net10\<Name>.dll`, AutoCAD
  2027 and later, `SeriesMin="R26.0"`), a component of `PackageContents.xml`
  each. AutoCAD 2027 is not binary compatible with 2025 and 2026, so one DLL
  never serves both. Its code is the same in both builds, without `#if` (both
  are .NET), and the .NET 10 SDK builds both. It defines a Lisp function the
  Lisp side checks before using it (`(if Agl:CleanStartup ...)`), and a window
  greys out what it does when it is not loaded. A plugin that reaches into
  AutoCAD itself by reflection (the lines of the command line) does nothing when
  it does not find what it looks for. A plugin never relies on a Lisp call made
  while AggioCad loads: it reads the `Dynalisp*` settings it needs itself when
  it starts (`FixedProfile\General` of `UserRegistryProductRootKey`, as
  `AggioCad.Startup.dll` and `Translations.cs` do), and asks the Lisp side for
  the state of the drawing when AutoCAD is idle. Every class that holds a
  `LispFunction` or a `CommandMethod` is listed in an `[assembly:
  CommandClass(...)]` of the plugin: AutoCAD registers the methods of those
  classes only (a static class cannot be listed), and a Lisp function it never
  registered makes every `(if Dyl:X ...)` of the Lisp side do nothing, with no
  error.
- A calculation that needs no AutoCAD (the simulation of a 2D detail, the
  reading of the data files of the core) is a **library of its own** with no
  reference to AutoCAD (`Installer\Simulation\Core`, `Installer\Core\Data`),
  compiled into its plugin (the plugin stays one DLL) and tested alone (`dotnet
  test Installer\Simulation\Tests`, `dotnet test Installer\Core\Tests`) by a
  workflow on each push that changes it (`.github/workflows/simulation.yml`,
  `core.yml`). A plugin builds on Linux too (`-p:EnableWindowsTargeting=true`,
  the .NET 10 SDK of Microsoft: the one of Ubuntu has no WPF, which a plugin
  without WPF does not need), so its DLLs can be built and committed from any
  computer.
- **The core of AggioCad in .NET** (`Installer\Core`, `AggioCad.Core.dll`, plan
  B) takes over, one step at a time, what Lisp does slowly in each drawing,
  never all at once: its first step reads the data files once per session
  (`Agl:Data`, see [User Files](../CONVENTIONS.md#user-files)). A function of
  the core gives exactly what the Lisp code it replaces gives, so the Lisp side
  calls it when it is defined and keeps its own code for when it is not
  (`Remote>>Agl:CsvReadLisp`), tested by the tests of its library on the data
  files of AggioCad themselves; its component is listed first in
  `PackageContents.xml`, so it is loaded before the first drawing.
    - What the C# of the core does as the Lisp does (the presets, groups,
      aliases, assemblies, materials and hatch presets of `Installer\Core\Data`,
      the settings of `Agl-Settings`, the layer keys, phases and draw order
      rules the reactors read (with `wcmatch`, `atoi` and `snvalid`), and what
      the windows show of them, with the `distof` and `rtos` they need) is
      checked against **witness files** taken in AutoCAD, never against what the
      Lisp is thought to do: `Installer\Core\Tests\Witness\Witness.lsp` (run by
      `Pst-DiagnosticsWitness`) runs the Lisp on the test cases of `Witness\In`
      (each a Contents and a User folder of its own, the Lisp pointed at its
      copy for a moment, the core hidden) and writes what it gives; its files,
      put in `Witness\Lisp`, are compared by `WitnessTests.cs`, line for line
      and each file written byte for byte. A step that moves more Lisp to the
      core adds its cases and its steps to both, and the witness is taken again.
      What the witness sets for a moment outside its copies (the `Dynalisp*`
      user settings of `Settings.txt`) it puts back as it was, a setting that
      was not there deleted again, whatever happened, and a function it hides is
      a local of a function made for it, so it comes back even on an error. The
      sections of Lisp code that is removed afterwards (the window code of a tab
      moved to .NET: `asmwin`, `asmtab`, `hptab`, `mattab`, then `qstab`) are
      moved from the last witness that has them to
      `Witness\Kept\<case>\Witness.txt`, compared as those of `Witness\Lisp` (a
      case without its kept file fails), and `Witness.lsp` stops writing them;
      those of the Settings window (`set vals <state>`) to
      `Witness\Kept\Settings.txt`, a state of `wt:setstates` added later having
      no values to be compared to.
    - The **Settings window** is made in .NET the same way
      (`Agl:SettingsWindow`, `Installer\Windows\SettingsWindow.cs`, on
      `Installer\Core\Data\Settings.cs`), its Lisp window code removed: the Lisp
      gives it the parts it has loaded (`Agl:SetHave`), runs the commands of its
      open buttons, and applies what it saved (`Agl:SetPending`: `Agl:SetApply`
      on the values it names in `DynalispSettingsPending`), right away or, saved
      from the Start page without a drawing, in the next drawing that opens.
    - The **Manager** moves to the core tab by tab (plan B): one window of
      `AggioCad.Windows.dll`, which reads and writes its data through
      `AggioCad.Core.dll` (one store of the data for the session). A tab moved
      to .NET has its Lisp window code removed, not kept for when the DLL is not
      loaded (the windows need `AggioCad.Windows.dll` anyway); what draws in the
      drawing stays in Lisp.
    - A tab in .NET is **one Lisp function of `AggioCad.Windows.dll`**
      (`Agl:AsmWindow` for the Assembly Presets, `Agl:HatchWindow` for the Hatch
      Presets, `Agl:MatWindow` for the Materials, `Agl:ShapeWindow` for Quick
      Shape, `Agl:QuickDrawWindow` for Quick Draw,
      `Installer\Windows\PresetTabs.cs`) that makes the values of its window
      with the core (`Installer\Core\Data\PresetTab.cs`, what every preset
      window does, and a class of its own for its App part: `AsmTab.cs`,
      `HatchTab.cs`, `MatTab.cs`, `ShapeTab.cs`, `QuickDrawTab.cs`), shows it,
      and reads back, checks and saves what was edited, with no Lisp in between:
      the Lisp gives it only what the Lisp alone has (the layer keys, the
      patterns of the support path of AutoCAD and their units, the tabs of the
      Manager, the Open Docs buttons) and runs what only the Lisp can (the
      windows still in Lisp, a pick in the drawing, the color window of AutoCAD,
      whether a new alias is a command of AutoCAD: `getcname`, status -4) when
      the window asks for it by a status, then calls it again to go on
      (`resume`, with what it gives the presets being edited). What the Lisp
      reads for the window and a click does not need (the `.pat` files of the
      support path) it gives only when the window opens and asks for it (status
      -3), so a click of the Manager is answered at once. Its values and its
      checks are those the preset engine gave, checked by the witness (sections
      `asmtab`, `hptab`, `mattab`, `qstab`, `qdtab`) before its Lisp window code
      goes. `AggioCad.Windows.dll` references `AggioCad.Core.dll` (never copied
      with it: the one AutoCAD loaded), and only a class of its own uses it, so
      the other windows open without it.
- A file edited by AggioCad at run time never goes under `Contents` (see [User
  Files](../CONVENTIONS.md#user-files)): an update replaces the shipped folders
  whole.

*Why: AutoCAD 2025 and later run .NET 8 and .NET 10 only, so one kind of build
serves them all and the code has no case for older versions, while the users of
an older AutoCAD keep a version that works and its fixes; one version number for
every reader, updates readable without a GitHub account while the source stays
private, users told what each update brings them, in their language, programmers
what each pull request changed in a line each, written as it is merged rather
than read from git, so it says what changed for its reader (Samuel, 2026-12-09),
sorted by what is new, what changed and what was fixed so each finds what
concerns them, in a line or two read at a glance, grouped and told by their
purpose, since a user does not know how it worked before (Samuel, 2026-12-12)
and a picture at its true size only where it shows more than the text, not a
list of changes to the code they never see, the users' edits kept by every
update, and nothing left behind by the uninstall unless the user saves it.; a
calculation tested apart is checked on every push, without AutoCAD; the core
grows by steps that each keep AggioCad working with or without its DLL, so each
one is tried in AutoCAD alone and nothing is rewritten at once; the container
the code is written in has no AutoCAD, so what the Lisp really gives is taken
where it runs, once, and checked on every push after; a window that cannot open
without its DLL gains nothing from a Lisp copy of itself, which would only have
to be kept the same; what a Lisp removed gave can never be taken again, so the
last witness of it is kept, and the C# stays checked against it; the 860
assemblies made into rows by the core, given to the Lisp and by the Lisp to the
window, then back the same way, took most of the time of their tab, which the
window spares by reading the core itself*
