# Catalogs

The Catalogs conventions of AggioCad, part of the [AggioCad
Conventions](README.md): read before changing the tool catalogs, their
palettes, tools, components and sizes, or what shows them (the tool palette, the
Gallery, the Components and Library tabs of the Manager). When a new convention
of this topic is agreed, add it here, with the reason for it.

- The **tool catalogs** are AggioCad's own replacement of the Tool Palettes, the
  Detail Component Manager and the Content Browser of AutoCAD Architecture
  (plan of 2026-12-17): one set of catalogs, shown by a docked tool palette, the
  Gallery and two tabs of the Manager (Components, Library). The reading and
  the writing are `Installer\Core\Data\Catalog.cs`, without AutoCAD.
- A catalog is a **folder of CSV files**, never a database or an XML file:
  `Catalog.csv` (its name, publisher, version, language), `Palettes.csv`,
  `Tools.csv`, `Components.csv`, a `Sizes\<component id>.csv` per component,
  later `Blocks\` and `Images\`. Its cells are read **by the name of their
  column** (any case, any order): a column added later is read by the code that
  knows it and kept, when the file is written again, by the code that does not.
- Every row has a stable **id** with its prefix: `pl-` a palette, `tl-` a tool,
  `cp-` a component. A palette names its tools by id (`Tools`, ids joined by
  `|`), a tool its component or preset by id: renaming never breaks a link, and
  a path is always relative to its catalog.
- A **tool** is of one **kind** (`Kind`): `component` (a `cp-` id, its `Size`
  the size drawn, empty for the first one), `preset` (`<Tool>:<id>` of a drawing
  tool, `QuickDraw:qd-Brick`), `command` (a command line), `block`
  (`<file>|<block>`) or `hatch` (an `hp-` id).
- A **component is a preset with a table of sizes**: its `Method` is the
  drawing tool that draws it (`QuickShape`, `QuickDraw`; more methods are rows
  of `Catalog.Methods`), its `Preset` the preset of that tool, its `Material`
  (empty: that of the preset) the material put over it. A **size** is a row of
  its Sizes file: its name first, then the columns of the preset it changes (the
  `Shape` of a stud, the `Width` of a board), never `Id`, `Group` or `Name`; an
  empty cell changes nothing. `Catalog.Apply` puts a size over the row of the
  preset, never changing the row read. A component is grouped by the **groups of
  the materials** (`MaterialGroups.csv`), with its **MasterFormat** number
  beside (`MasterFormat`, optional, for the keynotes to come), never in a
  MasterFormat tree.
- The catalogs are **layered**, the later over the earlier: the catalog of
  AggioCad (`Res\Catalogs\AggioCad`, read only), then the catalogs of the office
  (a network folder or a git repository, in the order the user lists them),
  then the **user's layer**, the copy of the catalog of AggioCad under `User`
  (`Bundle.UserPath`). A row whose id a later layer has again is replaced
  **whole**; a row of a later layer with `Hidden` 1 hides it; the Sizes file of
  the last layer that has one is read whole. Each item keeps the name of the
  layer it comes from (`Source`).
- AggioCad writes only the **user's layer**: a row put there replaces the row
  of its id (its cells not given and the columns AggioCad does not know kept,
  `Catalog.PutRow`), hides one (`Catalog.HideRow`) or is taken out to show the
  row of the layer under it again (`Catalog.ResetRow`); sizes are written whole
  (`Catalog.PutSizes`).
- What refers to something that does not exist (a tool of a palette, the
  component of a tool, the size of a tool, a method, a column a size cannot
  change, an id twice in one file) is a line of `Catalog.Problems`, never an
  error: the rest of the catalog is read all the same. A test checks the catalog
  of AggioCad has none, and that every preset it names is a default preset.
- The **tool palette** (`Agl-ToolPalette`) is a palette set of AutoCAD
  (`Installer\Windows\ToolPalette.cs`), docked or floating, never a window: it
  reads the catalogs itself, the Lisp gives it only the preview of each tool and
  draws the tool clicked (`Agl:ToolRun`), the size of a component put over its
  preset as it is read (`Catalog.Overrides`, through `Agl:CatalogRun`), never
  written to the presets file.
- A **component drawn keeps its id and its size**: every object it makes (its
  linework too) carries `Component`, `Size` and the `Piece` it is part of in
  its AggioCad data; a piece of Quick Shape also carries its insertion point
  and angle as a world point and direction (extended data `AGGIOCAD_PIECE`,
  moved and turned with the object), never as text. The Properties palette
  shows them (`Installer\Properties\Component.cs`) and draws a piece again at
  the size picked there (`Agl:ComponentSize`), where the piece is now.
- The **Components tab** of the Manager (`Agl-Components`,
  `Installer\Core\Data\ComponentTab.cs`) edits the components as the
  presets of a preset window: the components of every layer, the defaults
  (Reset) those of the layers under the user's, what is saved written to the
  user's layer only (a component of a lower layer deleted is hidden there,
  never taken out of its own layer). Its sizes are one cell of the window, a
  size on each line (its name, the value of the column its sizes change, the
  other columns as `Column=value;...`), edited as a list of rows; a new
  component gets its id (`cp-` and its name in PascalCase) when it is saved.
- A component says **how its pieces are placed** (`Layout`,
  `Catalog.Layouts`): one at a time (empty), a `Row` along a line (a piece
  every `Spacing`, else every length of a piece plus its `Joint`: columns of its
  sizes, never of the preset, a number with its unit or in drawing units), at
  the `Ends` of a line (Quick Shape both), or a `Surface` (Quick Draw, drawn
  with Pick in its Surface view, put over its preset by `Catalog.Overrides`).
  The pieces of a line are shown while its second point moves, never drawn
  before it is clicked.
- The content of AutoCAD Architecture (its palettes, its detail component
  database, its blocks) is **imported on the user's computer**, into the user's
  layer or an office catalog, never committed to AggioCad: it is under the
  licence of Autodesk. The catalog of AggioCad holds only AggioCad's own
  presets, materials and shapes.

*Why: the Tool Palettes, the Detail Component Manager and the Content Browser
keep their content in XML catalogs with absolute paths, an Access database and
an XML recipe per component, which cannot be read, compared, merged or shared
in git, and break when a drawing moves (Samuel, 2026-12-17: interesting but
terrible to work with and maintain). A folder of CSV files read by column name
is edited in any editor, compared and merged in git, and grows without breaking
an older reader. A component that is a preset keeps the materials, hatches,
assemblies and simulation of the presets, and two studs that differ only by
their size are one component. Layers keep the defaults in git, the office's
standards in one shared place and the user's changes apart, as the User Files
do. A point written as text stays behind when the piece is moved or copied;
AutoCAD moves a world point and turns a world direction of the extended data
with their object, so a piece is always drawn again where it is.*
