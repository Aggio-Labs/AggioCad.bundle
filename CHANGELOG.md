# What's New

What each version of AggioCad brings to the people who draw with it, newest
first: Dyl-Info shows it in its What's New window before an update, once after
it, and on its What's new button; the setup's release shows it as its notes. It
speaks to users only: what they can do now and where to find it, never how the
code changed (the history of the code is in git). CHANGELOG.fr.md is the same in
French.

Each version is a `## <version> - <date>` heading (the AppVersion of
PackageContents.xml); `## Next` holds what is merged and not released yet (a git
clone shows it). Each change is a `### <kind>: <title>` heading, its kind `New`
(a new tool, window or setting), `Change` (something that already existed works
or looks otherwise) or `Fix` (a bug fixed, or a way to track one down), the
changes of a version in that order: What's New shows them under New features,
Changes and Bug fixes. Then a line or two of text (a line starting with a dash
and a space is a bullet), short and plain: a new feature says what it lets you
do and where to turn it on (one or two sentences); a change says what it is for
(one sentence); a fix names what was wrong in its title, and adds one short
sentence at most. Group what goes together (one entry for a window and what came
with it), and tell its purpose, never every option or button: the reader does
not know how it worked before. At most one picture `![<what it shows>](<path>)`
on its own line, no link. A picture only when it shows what the text cannot say
as well (a new window, a new look), never a window whose change it does not
show; What's New shows it at its true size, smaller when it does not fit. Its
path is from the root of this repository
(`Contents/Resources/Docs/Plugins/images/ConvertedUnits-window.png`): AggioCad
shows the picture from the website when this computer does not have it. Plain
ASCII, checked by markdownlint (`.markdownlint.jsonc`): a blank line around each
heading, lines of 80 characters at most.

## Next

### New: Lineweights at their printed width

The lines can now show on the screen as wide as they print, for the scale of the
drawing, in place of the thin lines of AutoCAD that do not follow the zoom. Pick
the lineweight of each object, or the pen of the plot style of the layout, so a
heavy pen shows heavy before you print. In the Model tab the annotation scale
sets the width; in a layout each viewport shows its own scale. Turn it on in
Agl-Settings > Display > Scaled lineweights; the Assistant can tell why a line
looks too thick. Its open button gives layer 0 and the layers that do not print,
such as Defpoints, a lineweight of their own.

### New: Your drawing in the colors it prints in, or of its disciplines

Show every object on the screen in the color it prints in (Plot style), or in
the color of its discipline, major group or phase, without changing plots. Turn
it on in Agl-Settings > Display > Display colors. In Plot style, for the colors
and the lineweights, a tab without its plot style table is shown as not set,
and AggioCad tells you why. Its open button sets the colors, also the color of
layer 0 and of the layers that do not print, such as a gray for Defpoints.

### New: A display wheel at the cursor

A ring of choices opens around the cursor, as the radial menu of a 3D mouse:
one click switches the display colors or the lineweights at their printed
width, makes another phase active or turns Auto-phase on, without opening the
Settings. Open it with Ctrl+W, or a side button of your mouse or a key of your
choice, set with what each segment does in Agl-Settings > Display > Display
wheel, or type DW.

### New: See why a line looks the way it does

Move the cursor over the drawing: a small box follows it and shows the layer,
color, linetype and lineweight of each object as set and as they resolve, its
pen and the width and color it is shown in. Type LWM, or click Lineweight
Monitor in the Troubleshooting panel; press Escape to turn it off.

### New: Two softer model space backgrounds

Dark gray and Dark blue, the navy of old blueprints, are softer than black under
white lines. Pick one in Agl-Settings > Display > Model space.

### New: A tool palette beside the drawing

A palette that stays docked beside the drawing, with the tools you draw details
with: wood studs, steel tubes, bricks, blocks, insulation boards and the
materials of Quick Draw. Each tile shows what it draws and draws it with one
click; right-click a stud or a board to pick another size. Search a tool by its
name, or pick a palette with the pills. Click Tool Palette in the Draw panel, or
type TLP. A stud, a brick or a tube already drawn keeps its size: pick another
one in the Properties palette and it is drawn again in place.

### New: Studs in a row, at each end, and zones filled

The tool palette now places a whole row of studs at their spacing: click the
start of the wall and move, the studs show as you go, then click the end or type
a length. Jamb Studs puts a stud at each side of an opening, and Gravel Fill
fills the zones you click. A part of your own can be placed the same ways, in
Components.

### New: Your own components and their sizes

The parts of the tool palette, with their sizes, are now yours to change: a
wood stud in 2x4, 2x6 and 2x8, an insulation board from 25 to 100 mm. Give a
part another preset or material, add a size, or make a part of your own, and
the tool palette draws it. Your changes are kept apart, so an update never
overwrites them. Type Agl-Components, or pick the Components tab of the
Manager.

### Change: Settings in pages, with a side bar and a search

Agl-Settings now shows all its settings one page under the other, or one page
picked in a side bar, and a search finds any setting by its name or by what it
does. The settings that had their own window are
sections of these pages, each turned on by the switch next to its title.
Everything is set from there now: your files, the window sizes, the
commands and aliases, the layer keys, the draw order preset. The window opens
on all the settings, ready for a search. The preset windows open on every
group, or on the group shown last if you prefer: one choice in Settings for
all of them.

![The Settings window and its side bar](Contents/Resources/Docs/Core/images/Agl-Settings-window.png)

### Change: Open Docs is a small link

In every window, Open Docs is now a small link at the bottom left, away from
the buttons that close the window.

### Fix: New aliases did not reach your own aliases

Once you had changed an alias, the new aliases of AggioCad, such as TLP, never
came; they come now, and an alias you removed stays removed.

### Fix: Quick Draw stopped on a preset with its own band settings

Rigid Insulation, and any preset whose ends or corners are its own, stopped with
an error before the first point.

### Fix: System Variables opens with an empty profile

Agl-SysVars stopped with an error when its profile had no variable yet.

### Fix: The recording times all of AggioCad

DIAG-RECORD now also times Display colors, Scaled lineweights and the reactors,
so a slow moment names the part of AggioCad that ran in it.

### Fix: Draw Order, NCS layers and the plan layer presets

Agl-DrawOrder opens again, the NCS level 2 and 3 Civil layers are made, and all
eleven plan layer presets (A-FLOR, E-FLOR...) now have their file: the layers of
the plan in their colors, the others in gray.

## 2.3 - 2026-12-14

### New: Developer mode and its AggioDevs tab

For those who change AggioCad itself: turn on Developer mode in Agl-Settings to
get the AggioDevs tab, with the diagnostics and the tools of the code, and
AutoCAD stops asking before it loads the files of AggioCad.

### Change: AggioCad gets its own tab and commands

The tools of AggioCad are now named Agl- (Agl-Settings, Agl-Gallery...), and the
small programs of the DynALisp module move to a tab of their own. Your short
names, settings, looks and drawings carry over as they are.

### Fix: Make Layers asks for the stack, the discipline and the group

A layer list that leaves them open asks you for them before it makes the layers.

## 2.2 - 2026-12-10

### New: See your time and your edits on the Start page

The graph of the Start page can now show your active time, your editing time,
your edits or the objects you drew and erased, for each drawing and each
project. See how long a project really took.

### New: Read areas and lengths in the unit you need

The Properties palette also gives the area and the length of an object in square
meters, hectares, square feet, acres, meters or feet, whatever the units of the
drawing; click a value to copy it. Turn it on in Settings > Overrides >
Converted units.
![Converted units in the Properties palette](Contents/Resources/Docs/Plugins/images/ConvertedUnits-window.png)

### New: Five more looks for AutoCAD

Blueprint, Forest, Ember, Plum and Midnight color the ribbon, the palettes, the
file tabs and the AggioCad windows. Pick one in Settings > Display > Interface.

### Change: One Gallery to draw, one Manager to set up

Quick Draw and Quick Shape now share one light Gallery, quicker to pick from so
you can draw on the fly: type to search as soon as it opens. Right-click a tile
to open its settings in the Manager.
![The Gallery](Contents/Resources/Docs/Draw/images/Agl-Gallery-shapes.png)

### Change: Quick Draw respects what is already drawn

Hatching an area no longer draws a second border over the lines already there,
and a hidden layer is asked about instead of being turned on behind your back.

### Change: Layer Keys, Draw Order and four more tools in new windows

They open in windows like the rest of AggioCad: in your colors, resizable, and
edited in place.

### Change: Hatches at a true-to-life size

The hatch presets shipped are no longer far too large, and keep their size on
paper at every scale. Your own presets are kept.

### Change: No more pause after big commands

Auto layer keys, Auto-phase and Auto draw order handle thousands of pasted or
exploded objects in one go.

### Change: Settings open from the Start page

No blank drawing to open first.

### Change: What's New and the docs, easier to read

What's New shows one version at a time, sorted into new, changed and fixed, and
each tool has a short page on the docs website.

### Change: The Assistant gets its own installer

Install the Aggio Labs Assistant for AutoCAD only if you want Claude in your
drawings.

### Fix: Make Layers reads lists edited in Excel

A comma in a description no longer stops it.

### Fix: Pick hatches only the area you click

One hatch, as HATCH makes it, with nothing spilling around hidden objects.

### Fix: The Start page counts your time, each project keeps its color

The active time shows again, two projects no longer share a color, and the band
of a locked drawing's tab is in its place.

### Fix: An older AggioCad no longer overwrites your time, tasks and colors

### Fix: The ribbon no longer freezes in a second drawing

### Fix: A layer picked for one object no longer goes to the whole drawing

## 2.1 - 2026-11-27

### New: A Start page made for your work

Open AutoCAD on your templates, your pinned and recent drawings, your projects,
the time spent on each and their tasks. Turn it on in Settings > Overrides >
Start page.
![The Start page](Contents/Resources/Docs/Core/images/Agl-StartPage-window.png)

### New: A dark AutoCAD from top to bottom

The ribbon, the palettes, the tabs and the title bar take the dark colors of the
AggioCad windows, easier on the eyes. Pick it in Settings > Display > Interface.

### New: Know at a glance which project a drawing belongs to

A thin band of color on each file tab, the same for every drawing of a project.
Turn it on in Settings > Display > File tabs.

### New: Your sheet sets are back when AutoCAD starts

With Reopen sheet sets on (Settings > Overrides), the sheet sets you had open
come back at each start.

### Change: Assemblies of the code, without the long list

Each assembly of the code appears once, and you pick its variant (B6a to B6e) in
a list.

### Change: A Manager that keeps up with you

Each tab opens in about half a second, without flickering.

### Change: What's New for you

This window now tells what each version brings you.

### Fix: A zoom or pan that freezes now and then can be caught

Type DIAG-RECORD, click Bug now when it happens, and send the recording with
your report.

## 2.0 - 2026-11-25

### Change: Ready for AutoCAD 2025, 2026 and 2027

AggioCad 2.0 is made for AutoCAD 2025 and later. Still on AutoCAD 2015 to 2024?
Keep version 1.2: it still gets fixes, and its setup is on the releases page.

## 1.2 - 2026-11-25

### New: The Manager, all your presets in one window

Quick Draw, Assembly Presets, Quick Shape, Materials and Hatch Presets become
the tabs of one window: go from a preset to its assembly, its material and its
hatch in one click, and keep it open while you draw.
![The Manager](Contents/Resources/Docs/Draw/images/Agl-Manager-window.png)

### New: See how your detail behaves with heat and moisture

Dyl-Simulation shows where heat escapes from a 2D detail drawn with materials,
where vapour may condense, and how moisture builds up month by month, by the
methods of ISO 10211, 6946 and 13788. Find the weak spots of a detail while it
is still on paper.
![A simulated detail](Contents/Resources/Docs/Analysis/images/Agl-Simulation-window.png)

### New: Ask Claude about your drawing

Ask a question about the drawing in plain words, or ask for a change: the
Assistant makes it once you approve. Text Fix corrects the texts of a drawing in
one go. Off until you turn it on.

### New: Know what each object is made of

Give a material to what you draw, copy it from one object to another, and show
what each object is made of. The assemblies of the building code come with their
fire and sound ratings, ready to check against the code.
![The materials of a drawing](Contents/Resources/Docs/Draw/images/Agl-MaterialAssign-window.png)

### Change: Windows that fit your screen

Every window fits your screen, can be resized and opens again where you left it.
Hatch previews show the Drafting patterns at 1:1.

### Change: Drawings open faster

AggioCad now adds only about 0.4 s when a drawing opens.

### Fix: SAVE and SAVEAS no longer answer Unknown command

### Fix: Make Layers and Batch Insert work again

## 1.1 - 2026-11-20

### New: The docs on the web, in English and French

Every Open Docs button opens the page of its tool on the docs website, in the
language you chose in Dyl-Settings > Environment. Read them on any computer,
even one without AggioCad.

### New: The ribbon speaks your language

The AggioCad ribbon is in the language of your AutoCAD, its panels and buttons
alike. Nothing to set: it follows the AutoCAD you open.

### New: Revisions shared by the whole team

Keep the revisions of a Project Navigator project and of its sheets in one
place, stored with the project, so everyone working on it sees the same list.
![The Revisions window](Contents/Resources/Docs/Output/images/Agl-Revisions-window.png)

### New: Hatch presets and groups

Save your hatches as presets, sort every preset tool into the same groups, and
rebuild a missing pattern from a hatch of the drawing with Pick hatch.
![The Hatch Presets](Contents/Resources/Docs/Draw/images/Agl-HatchPresets-window.png)

### New: Fewer clicks, a cleaner command line

Pick Auto-phase, Phase and the levels of Layer Transfer right on the ribbon.
With Clean startup (Dyl-Settings > Overrides), the command line keeps only the
useful lines once AutoCAD has started.

### New: A report to send when something goes wrong

Dyl-Diagnostics writes in one click a report of your setup, your settings and
the drawing. Read it, then attach it to a report: nothing is sent without you.

### Change: More words known by the French dictionary

The French spell dictionary knows more words.

### Fix: Works in AutoCAD in French and other languages

### Fix: AutoCAD Architecture no longer freezes with auto-phase on

It could freeze on the first drawing opened.

### Fix: Quick Draw Gallery shows every group

The empty groups too.

## 1.0 - 2026-11-09

### New: The first release

About 40 AggioCad tools and over 100 tools by Lee Mac, each with its page in the
docs, in one setup.

- Dyl-Suite: turn each command on or off, choose its aliases, open its docs.
- Dyl-Settings: every setting in one place, from the drawings to the display.
- Dyl-UserFiles: your edits survive every update, and move to another computer
  with Export and Import settings.
- Dyl-Info: tells you when a new version is out and installs it when AutoCAD
  closes.
