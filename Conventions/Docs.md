# Docs

The Docs conventions of AggioCad, part of the [AggioCad
Conventions](../CONVENTIONS.md): read before changing a docs page, the docs
website or their translation. When a new convention of this topic is agreed, add
it here, with the reason for it.

- The docs are **two sets**, a page of each for every tool, with the same name:
    - The **User Guide** (`Docs`) is for the user, as Lee Mac's pages: what the
      tool does in a few sentences, *How To Use* in steps, its windows, its
      ribbon, what is good to know, its limitations and its commands and
      aliases. No file path, function, variable or setting name (but the labels
      the user sees and the commands typed). Every Open Docs button opens it.
    - It is **short and plain**: what the tool does in one or two sentences,
      *How To Use* in four or five steps, a line for each part of its window,
      *Good To Know* and *Known Limitations* in short bullets. Each sentence
      says what the user does or sees in AutoCAD, never how AggioCad does it: no
      programming language, plugin, library, file format or code word (Lisp,
      .NET, DLL, CSV, XAML, ObjectDBX, extended data...), and no number or rule
      the user does not act on. What is left out goes in the Developer docs.
    - Its program table, at the top, holds first its commands apart from their
      short names: *Command* (its main command, then its child commands, as
      their Lisp file spells them) and *Default aliases* (the short names
      AggioCad gives them, never the user's), both written by `BuildDocs.py`
      from `StartupSuite.csv` and `Aliases.csv` and read by the search of the
      website (a page the Startup Suite does not index, the core or a window,
      writes them by hand), then, for a window what opens it (*Opened by*), its
      windows (*Windows*, written by `BuildDocs.py`) and only what it needs
      beyond AggioCad itself (*Requires*: a Claude account, a GitHub account);
      never the version of AutoCAD, said once on the home of the website, nor
      the licence; nothing technical. It has no *Commands* section of its own
      when the aliases block written by `BuildDocs.py` (`<!-- dyl:aliases -->`)
      lists them, and a link to its commands points to `#aliases`.
    - The tools it works with are a section of their own, **Works With**
      (*Fonctionne avec*), just under *How To Use*: a link to each one and how,
      in a few words (*Materials - what each preset is made of*), changed on
      both pages when it goes both ways.
    - The **licence** has its own page, `Docs\Licence.htm` of the host,
      `Contents\Resources` (beside its index, which links to it, and *Licence*
      at the foot of the navigation column of the website): what the user may
      do, the terms of the Lee Mac samples, and the credits of the tools based
      on the work of another author, which the program table no longer holds.
    - A program with **windows of its own** (the rows `<tr class="window">` of
      the index of its module, under it or naming it in *Window of ...*) shows
      them on its page too, under *Its Windows*, after the section of its own
      window: `BuildDocs.py` writes it (`<!-- dyl:windows -->`) with, for each
      window, the first paragraph of its page, its pictures and the section of
      its window (*`<Name>` Window*, *The Window*), then a link to its page. A
      window is described on its own page only, the block is never edited by
      hand.
    - Its **pictures** are shown at their **true size**, one pixel of the screen
      for one pixel of the window at 100 % (a PNG of `Shots` at 192 dpi is shown
      at half its pixels, its `pHYs` read by `BuildSite.py`), never enlarged to
      fill the width of the column; a picture wider than the column (or the
      screen) is scaled down to fit in it whole, never cut or scrolled. A window
      is drawn **twice**, by `Shots`: in **AggioCad Dark**, the default look of
      the Interface, shown in the dark mode of the website, and in the **light
      theme** of AggioCad (`<Page>-window-light.png` beside it), shown in its
      light mode; never a copy in another look (Midnight, Blueprint...). A
      picture never shows the title bar of the window (its name is the heading
      above it) nor a frame drawn around it: the window has its own edge.
    - A **large window of several sections** (the list, the name, the preview,
      the parameters, the buttons of Quick Draw) gets **one picture per
      section**, never one picture of the whole window: the section of the
      window on the page is divided into one sub-heading per section, each with
      its picture (`<!-- picture: images/<Page>-<section>.png -->`) and its
      buttons and boxes, each with what it does in a few words. A small window
      keeps one picture, `<Page>-window.png`. A section that is a long list of
      rows alike (the presets of Quick Draw) keeps a few of them (the Rows
      column of `Shots.csv`), and a section of a few buttons is drawn alone, so
      each picture stays low on the page.
    - It names the picture of its window and the GIF of a sample use in
      placeholders, `<!-- picture: images/<Page>-window.png -->` and `<!--
      picture: images/<Page>-use.gif -->`, after its description. The website
      shows a picture once its file is in `images`, nothing before;
      `BuildDocs.py --missing` lists the pages still without.
    - The **Developer docs** (`DevDocs`) are for whoever reads or changes the
      code: the source files and the data (files, dictionaries, `Dynalisp*`
      settings), when each part loads, each command and reactor step by step
      through its functions, the functions another App can call, what
      `Agl-Diagnostics` checks, and the technical limits. They start with a link
      to their User Guide page. Layer Phase (`Docs\Layer\Agl-LayerPhase.htm`,
      `DevDocs\Layer\Agl-LayerPhase.htm`) is the model of both.
    - A new tool gets both pages in the same change. A detail moves to the set
      it belongs to: how to use it in the guide, how it is made in the dev docs,
      never the same text in both.
    - The Developer home of the website is made by `BuildSite.py` as the User
      Guide home; `README.md` is its page *Read me* (`dev/readme.html`), and its
      conventions `CONVENTIONS.md` and the files of `Conventions`, all rendered
      by `BuildSite.py` (`dev/conventions.html`,
      `dev/conventions/<Topic>.html`): a link of theirs to a file that is not on
      the website keeps its text only, and is reported.
- **Every page of the website has the same frame**, made by `BuildSite.py`,
  never written in a page: the header (the logo, a link to the home of its set,
  and the EN | FR switch), the **navigation column** (first the link to the
  other set, *Developer docs* in the User Guide and *Back to the User Guide* in
  the Developer docs, leading to the same tool there, else to the home of that
  set; in the Developer docs their home, *Read me* and the conventions; then
  *AggioCad*, the host, and the section *Modules*, a sub-section per module
  named after it (*DynALisp*, *LeeMac*): every page of the host or of the module
  of the page under its link, by group, the windows of a program under it, the
  page shown picked; then *What's New* and the *Licence* at its foot), the
  **path** above its title (module / group / program of a window) and the same
  footer linking the Licence (the credits of a page of Lee Mac kept as they
  are). The link back to the index at the end of a page is dropped on the
  website. `docs.css` lays the page out as a Swiss grid: the sections numbered
  in the margin under a rule, all that follows a section heading on the axis of
  its text, 100 px further in; a page opened from a git clone, without the
  frame, keeps the same look without the column. The **two homes**, of the User
  Guide and of the Developer docs, are made alike and kept simple, never a
  promotional text: the banner, two buttons (*Download* and *All the tools*;
  *Source on GitHub* and *Read me*), on the User Guide home only the version of
  AutoCAD it needs in a short line (said only there), the search box of the
  tools (their developer pages on the Developer home) and the cards on two
  levels: *AggioCad*, the host, then *Modules*.
- The **website is in the colours of the windows**: its dark mode has the
  background and the greys of AggioCad Dark, its light mode those of the light
  windows of AggioCad (`Theme` of `Installer\Windows\Engine\Session.cs`), so the
  margin of a picture melts into the page and the window sits on it as on the
  screen; the colours of the logo give its links and commands.
- The docs open on the **docs website**,
  <https://aggio-labs.github.io/AggioCad.docs/> (`*agl:docsweb*`), never from the
  `Docs` folders, which the setup does not install:
    - They are edited only in this repository, in the `Docs` and `DevDocs`
      folders of the host (`Contents\Resources`) and of each module. Every push
      to `main` that changes them publishes them (`.github/workflows/docs.yml`;
      **temporarily, during development, every push to any branch**, the last
      push winning: `branches: ['**']` in `docs.yml`, back to `[main]`
      afterwards): `Installer\Docs\BuildSite.py` builds the website (the User
      Guide of the host, `AggioCad/`, and of each module in a folder of its own,
      the Developer docs under `dev/`, `docs.css` at its root, the User Guide
      home listing AggioCad and its modules at its root, with a search box that
      filters the tools of every module by name, command, alias or keyword (read
      from the module indexes and the pages and written in the home itself, so
      it fetches nothing), the link to the other set at the top of the
      navigation column of every page, and *What's New* near its foot, leading
      in the User Guide to the page of every version released for the users,
      `Resources\Docs\Core\Agl-WhatsNew.htm`, in the language of the page) and
      the workflow pushes it to the public repository
      `Aggio-Labs/AggioCad.docs`, whose GitHub Pages publish it. That repository
      is generated: it is never edited. A page the website has is never removed
      from it, even when it is renamed, moved or deleted in the docs: an
      installed version still opens it at the path of its own list.
    - The *What's New* of the Developer docs, `dev/whats-new.html`, is made by
      `BuildSite.py` from `CHANGELOG.dev.md` (see [Versions And
      Updates](VersionsAndUpdates.md)), each pull request number linked to
      GitHub. The two What's New lead to each other by the link of the column to
      the other set.
    - A page is still named by its path in the `Docs` folder of its module
      (`Agl:DocsTile`, `Agl:SuiteDocs`, the first module whose `Docs` has it,
      the host first); a page of the host is `AggioCad/<path>` on the website, a
      page of a module `<Module>/<path>`. The list of the pages of the website,
      `Contents\Resources\DocsPages.txt`, written by `BuildDocs.py` with the
      pages git knows only (never those of `MyTools`, ignored), is installed: a
      page of the list opens on the website (`Agl:DocsTarget`), found by
      `Agl:DocsFind` in place of `findfile`; a page the list does not have (the
      docs of a module of one's own, `MyTools`) opens from the computer.
    - A page of the LeeMac sample module begins with a note saying it is
      delivered for consistency purposes only, as the docs of the sample module,
      that the program and its description are the work of Lee Mac, who keeps
      all the credit for them, with a link to the original page on his website.
      `BuildDocs.py` reports a page without it.
    - `BuildDocs.py --check` writes nothing and fails when a page or
      `DocsPages.txt` is not up to date, or a LeeMac page has no credit: the
      docs workflow and `Build.ps1` run it, so a page added without running
      `BuildDocs.py` stops the publication and the setup instead of shipping a
      list that does not have it.
- The User Guide is **in English and French**: a page is `Page.htm` (English,
  the one every link and `Agl:DocsTile` names) and its French copy `Page.fr.htm`
  beside it, in the same folder. The Developer docs are in English only (their
  FR switch is greyed out):
    - A docs page opens in the language of AggioCad (*Language* in the
      Environment section of Agl-Settings, `Agl:Lang`), English when the page
      has no copy in it. Every page is opened through `Agl:SuiteDlgShell`, which
      calls `Agl:DocsTarget` (Docs region of `AggioCad.mnl`).
    - Every page has the **EN | FR switch** at the top right of its header,
      greyed out for a language it has no copy in yet. `python
      Installer\Docs\BuildDocs.py` writes it, sets `<html lang>` and points the
      links of each page to the pages of its language; run it after adding,
      translating, moving or deleting a page, and commit what it changed (with
      `DocsPages.txt`). It reports the broken links and how many pages are
      translated (`--missing` lists the others).
    - A French page translates the text and keeps what AggioCad shows in English
      as it is: the labels of the windows, the commands, aliases, settings and
      file names, in English (*Open Docs*, *Save*, `Agl-Settings`,
      `DynalispReactors`). The ribbon is translated: a French page names its
      panels and buttons by their French labels (*Dessin rapide*, *Transférer*).
      AutoCAD terms are those of the French AutoCAD (calque, hachure, ruban,
      groupe de fonctions, ligne de commande).
    - A change to a page that has its French copy is made in both, in the same
      change. A new page may come in English alone: its switch shows FR greyed
      out until its copy is added.
    - The Lee Mac pages of the LeeMac sample module are their author's: they
      stay in English.

*Why: a tool is learned from its User Guide and changed from its Developer docs,
each written for its reader and never the same text twice; a tool is rarely used
alone, so its page says what it works with and leads there, and a window opened
from a program is learned with it, on its page, from the one text of the window
kept on its own page; the version of AutoCAD and the licence are the same for
every tool, said once; every page of the website is found and read the same way,
its module always beside it and its place above its title, and the other set is
reached from the column where every page is found, each set keeping its own
home, both alike and simple, a banner and a search box rather than a text to
sell it (Samuel, 2026-12-09); a command and its alias are typed alike but are
not the same thing, the alias being the user's to change, so the header shows
them apart; a user skims a page while drawing, so it says only what to do and
what is seen, and its pictures look like the window on their screen, light or
dark as the page they read; a picture of a whole large window, at its true size,
was wider than the page and showed a dozen controls at once, while a section
shown beside the lines that describe it is read at a glance; a picture enlarged
past its size looks blurred and unlike the window on the screen, while one cut
or scrolled hides part of the window, and a list of forty rows alike says
nothing more than six; the docs are read in the language the user works in when
it is translated, on a website that anyone can reach without installing AggioCad
and that a lighter setup leaves out of the installation.*
