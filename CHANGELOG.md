# What's New

What each version of AggioCad brings to the people who draw with it, newest first:
Dyl-Info shows it in its What's New window before an update, once after it, and on
its What's new button; the setup's release shows it as its notes. It speaks to users
only: what they can do now and where to find it, never how the code changed (the
history of the code is in git). CHANGELOG.fr.md is the same in French.

Each version is a `## <version> - <date>` heading (the AppVersion of
PackageContents.xml); `## Next` holds what is merged and not released yet (a git clone
shows it). Each change is a `### <kind>: <title>` heading, its kind `New` (a new tool,
window or setting), `Change` (something that already existed works or looks
otherwise) or `Fix` (a bug fixed, or a way to track one down), the changes of a version
in that order: What's New shows them under New features, Changes and Bug fixes. Then a
few lines of text (a line starting with `- ` is a bullet), the more for the more it
brings: a new feature says what it lets you do, why it helps and where to turn it on
(two to four sentences); a change says what is different (one or two sentences); a fix
names what was wrong in its title, and adds one sentence at most. At most one picture
`![](<path>)` on its own line, no link. A picture only when it shows what the text
cannot say as well (a new window, a new look), never a window whose change it does not
show; What's New shows it at its true size, smaller when it does not fit. Its path is
from the root of this repository
(`Contents/Resources/Docs/Plugins/images/ConvertedUnits-window.png`): AggioCad
shows the picture from the website when this computer does not have it. Plain ASCII.

## Next

### New: Lineweights at their printed width
The lines can now show on the screen as wide as they print, for the scale of the drawing, in place of the thin lines of AutoCAD that do not follow the zoom. Pick the lineweight of each object, or the pen of the plot style of the layout, so a heavy pen shows heavy before you print. In the Model tab the annotation scale sets the width; in a layout each viewport shows its own scale. Turn it on in Agl-Settings > Display > Scaled lineweights; the Assistant can tell why a line looks too thick.

### Change: The small programs get a DynALisp tab of their own
The AggioCad tab keeps the tools of AggioCad: drawing, layer standards, output, setup and diagnostics. The small programs of the DynALisp module (layer lists, text, cleaning, utilities, drawing scales) are now on a DynALisp tab beside it.

### Change: The commands of AggioCad start with Agl-
The tools of AggioCad itself are now named Agl-: Agl-Settings, Agl-Gallery, Agl-Manager, Agl-QuickDraw, Agl-Diagnostics and the others. Type Agl in the command line to list them. Your short names (QD, DIAG...) still work, and the small programs of the DynALisp module keep their Dyl- names. The messages and diagnostics reports of AggioCad name it AggioCad too (Pst-DiagnosticsAggioCad, still DIAG-INSTALL).

### Change: AggioCad names its files and settings AggioCad
The look of the interface you had keeps its colors and is now called AggioCad Dark. Saved settings are an AggioCad Settings folder (the DynALisp Settings you saved still import), the File Preferences profile becomes AggioCad the next time you run Agl-SetFilePrefs, the plot styles are Agl Standard, Black, HalfColor and Thinner, and the templates Agl Detail and Agl Architectural Detail. The materials, phase and draw order of your drawings are still read.

## 2.2 - 2026-12-10

### New: See your time and your edits on the Start page
Pick what the graph of the Start page shows: Active, the time your hands are on the mouse or keyboard; Working, the time spent on a drawing, reading included; Active editing and Editing, that time from a change to its save; Edits and Plugin edits, how many commands, and changes made by a plugin such as the Assistant, changed your drawings; or Added and Erased, how many objects you drew and erased. The counts are kept when you save, in all and for this session. The drawings of a sheet set or a project are listed under it, with its total. Compare how long a project really took with how much of it was drawing.


### New: Read areas and lengths in the unit you need
No more converting by hand: select an object and the Properties palette also gives its area and its length in the unit of your choice, square meters, hectares, square feet, acres, meters or feet, whatever the units of the drawing. Click a value to copy it into a report or an email. Turn it on in Dyl-Settings > Overrides > Converted units.
![](Contents/Resources/Docs/Plugins/images/ConvertedUnits-window.png)


### New: Five more looks for AutoCAD
Dress AutoCAD in the colors you like: Blueprint (blue), Forest (green), Ember (warm brown) and Plum (violet) join DynALisp Dark, the neutral grey by default, and Midnight, the former blue-grey made a little deeper. Each look colors the ribbon, the palettes, the file tabs and the AggioCad windows alike. Pick one in Dyl-Settings > Display > Interface; the look you had keeps its colors.


### Change: A hidden layer is asked about, never turned on behind your back
When Quick Draw or Quick Shape is about to draw on a layer that is off or frozen, it asks whether to turn it on, or to draw on it as it is. With Auto-phase on, Phase lets you pick the right phase first, if you forgot to change it.


### Change: Type in the Gallery as soon as it opens
The search box of the Gallery is ready when it opens: type a few letters of a preset to find it, no click needed. In every search box, the cursor now starts where the text goes, and the hint makes way for it.


### Change: Hatch what is drawn without a second border
Pick, Select and Replace no longer draw the border of the preset over the lines already there. When the preset has a border, Quick Draw asks whether it replaces the existing border: answer Yes and the lines around the area are erased and the border of the preset is drawn in their place, in the active phase when Auto-phase is on.


### Change: One Gallery to draw, one Manager to set up
The Gallery now holds Quick Draw and Quick Shape, in two tabs: a light, see-through panel without title bar or buttons. Click a Quick Draw preset, then a method, or click a Quick Shape preset, each tile showing its shape, and drawing starts. Drag it by any empty spot, close it with the cross or Esc. Settings stay in the Manager: right-click a tile and choose Edit hatch preset to open its hatch in Hatch Presets. Pick a scale in its Scale list to see the hatches at that scale; it opens at the scale of the drawing. Sort orders the tiles: the presets you drew last first, by name, or by type.
The Draw panel of the ribbon follows: Gallery and Manager replace the buttons of Quick Draw, Quick Shape, Materials and Hatch Presets and their lists, beside Assign, Match and Show Material. The AggioCad panel, with Settings and Info, moves to the left end of the tab.
![](Contents/Resources/Docs/Draw/images/Agl-Gallery-shapes.png)


### Change: Layer Keys, Draw Order and four more tools in new windows
Layer Keys, Draw Order, Data Links, Layer Phase, Object Layer Keys and Quick Select Similar open in windows like the rest of AggioCad: in your look, resizable, and edited in place, with no small dialog for each row. Filter and sort the layer keys, see their color, and reset only the ones you changed. Draw Order adds Select Unmatched, to pick the objects no rule orders. Quick Select Similar now speaks English.


### Change: Hatches at a true-to-life size
The hatch presets shipped now draw at a size that reads right on paper: concrete, plywood, wood, gypsum, mortar, gravel and the other patterns of AutoCAD Architecture are no longer far too large. The patterns of AutoCAD Architecture are read as metric, as AutoCAD Architecture draws them: a concrete at 2.5 is drawn at 25 at 1:10. None is annotative anymore: they follow the drawing scale (Adaptive scaling), and keep their size on paper at every scale. If you changed your hatch presets, yours are kept: Reset Selected or Reset All in Dyl-HatchPresets gives you the new ones.


### Change: Auto layer keys, Auto-phase and Auto draw order keep up with big commands
Paste or explode thousands of objects and they land on their layer key, in the active phase and at their draw order level in one go, without the pause you had before, always in that order. A setting changed in Dyl-Settings applies to every open drawing at once.


### Change: Settings open from the Start page, no drawing needed
Click Settings at the foot of the Start page: the Settings window opens at once, without opening a blank drawing first. The next drawing you open applies what you saved.


### Change: What's New, easier to scan
You are reading it: one version at a time, with the list of its changes at the top, sorted into what is new, what changed and what was fixed. All releases shows every version.


### Change: The Assistant gets its own installer
Install the Aggio Labs Assistant for AutoCAD only if you want Claude in your drawings. It still knows your materials and presets, and picks up your last conversation.


### Change: A docs website easier to find your way in
The docs follow your screen, light or dark, list every tool by group on the left, and show the commands and aliases of each tool at a glance.


### Change: Allow Lisp, right in the Assistant palette
Allow Lisp is now in the ... menu of the Assistant palette, and stays on if you had turned it on.


### Change: Docs you read in a minute
Each page of the docs says what you do and what you see, in a few lines, with the windows at their true size.


### Fix: Make Layers reads a layer list with commas in its descriptions
A list edited in Excel, whose cells with a comma are in quotes, stopped Make Layers with an error.

### Fix: Pick hatches only the area you click
Quick Draw's Pick makes one hatch, as AutoCAD's HATCH does, instead of many pieces that could spill around hidden objects.


### Fix: An older AggioCad no longer overwrites your time, tasks and colors
A version older than the one that saved your active time, your tasks, your previews or your project colors now leaves them as they are and says so, instead of writing them back without what it does not know.

### Fix: Each project keeps a color of its own
Two projects no longer share a color while others are free, and the dot of a drawing on the Start page has the color of its file tabs.


### Fix: The project band of a locked drawing's tab in its place
The colored band of a drawing opened read-only or locked by someone else now stands before its padlock, as on the other tabs, not between the padlock and the name.


### Fix: The Start page now counts your active time
It stayed at No active time: your time in each saved drawing now shows each time you come back to the Start page.


### Fix: The ribbon no longer freezes in a second drawing
After editing a text or a dimension in a second drawing, the ribbon and the palettes could stop answering for minutes.


### Fix: A layer picked for one object no longer goes to the whole drawing
With Auto draw order on, picking a layer in the Layers list of the ribbon could move most of the drawing to it.

## 2.1 - 2026-11-27

### New: A Start page made for your work
Open AutoCAD on what matters to you: your templates, your pinned drawings, sheet sets and projects, your recent drawings with a picture of each, the time spent on each drawing day by day, and the tasks of each project. Double-click a drawing to open it. Turn it on in Dyl-Settings > Overrides > Start page.
![](Contents/Resources/Docs/Core/images/Agl-StartPage-window.png)

### New: A dark AutoCAD from top to bottom
The ribbon, the palettes, Properties, the status bar, the file tabs, the title bar and the Start tab all take the same dark colors as the DynALisp windows, and the drawing area can follow: easier on the eyes over a long day of drawing. Pick it in Dyl-Settings > Display > Interface. An experiment that Autodesk does not support.

### New: Know at a glance which project a drawing belongs to
A thin bar of color on each file tab, the same for every drawing of a project or a sheet set, so the drawings of each project stand out among the open ones. Handy when several projects are open at once. Turn it on in Dyl-Settings > Display > File tabs.

### New: Your sheet sets are back when AutoCAD starts
AutoCAD forgets the sheet sets of the Sheet Set Manager when it closes. With Reopen sheet sets on, they open again at each start, until you close them yourself: no more opening each one by hand every morning. Turn it on in Dyl-Settings > Overrides.

### Change: Assemblies of the code, without the long list
In Assembly Presets, each assembly of the code appears once (B6), and you pick its variant (B6a to B6e) in the Variant list of the Layers box.

### Change: A Manager that keeps up with you
Each tab of the Manager opens in about half a second, Assembly Presets included, without flickering.

### Change: What's New for you
This window now tells what each version brings you, with pictures.

### Fix: A zoom or pan that freezes now and then can be caught
Type DIAG-RECORD, click Bug now when it happens, then Stop, and send the recording with your report.

## 2.0 - 2026-11-25

### Change: Ready for AutoCAD 2025, 2026 and 2027
DynALisp 2.0 is made for AutoCAD 2025 and later. Still on AutoCAD 2015 to 2024? Keep DynALisp 1.2: it still gets fixes, and its setup is on the releases page.

## 1.2 - 2026-11-25

### New: The Manager, all your presets in one window
Quick Draw, Assembly Presets, Quick Shape, Materials and Hatch Presets become the tabs of one window: go from a preset to its assembly, its material and its hatch in one click, and keep it open while you draw.
![](Contents/Resources/Docs/Draw/images/Agl-Manager-window.png)

### New: See how your detail behaves with heat and moisture
Dyl-Simulation shows where heat escapes from a 2D detail drawn with materials, where vapour may condense, and how moisture builds up month by month, by the methods of ISO 10211, 6946 and 13788. Find the weak spots of a detail while it is still on paper.
![](Contents/Resources/Docs/Analysis/images/Agl-Simulation-window.png)

### New: Ask Claude about your drawing
Ask a question about the drawing in plain words, or ask for a change: the Assistant makes it once you approve. Text Fix corrects the texts of a drawing in one go. Off until you turn it on.

### New: Know what each object is made of
Give a material to what you draw, copy it from one object to another, and show what each object is made of. The assemblies of the building code come with their fire and sound ratings, ready to check against the code.
![](Contents/Resources/Docs/Draw/images/Agl-MaterialAssign-window.png)

### Change: Windows that fit your screen
Every window fits your screen, can be resized and opens again where you left it. Hatch previews show the Drafting patterns at 1:1.

### Change: Drawings open faster
DynALisp now adds only about 0.4 s when a drawing opens.

### Fix: SAVE and SAVEAS no longer answer Unknown command

### Fix: Make Layers and Batch Insert work again

## 1.1 - 2026-11-20

### New: The docs on the web, in English and French
Every Open Docs button opens the page of its tool on the docs website, in the language you chose in Dyl-Settings > Environment. Read them on any computer, even one without DynALisp.

### New: The ribbon speaks your language
The DynALisp ribbon is in the language of your AutoCAD, its panels and buttons alike. Nothing to set: it follows the AutoCAD you open.

### New: Revisions shared by the whole team
Keep the revisions of a Project Navigator project and of its sheets in one place, stored with the project, so everyone working on it sees the same list.
![](Contents/Resources/Docs/Output/images/Agl-Revisions-window.png)

### New: Hatch presets and groups
Save your hatches as presets, sort every preset tool into the same groups, and rebuild a missing pattern from a hatch of the drawing with Pick hatch.
![](Contents/Resources/Docs/Draw/images/Agl-HatchPresets-window.png)

### New: Fewer clicks, a cleaner command line
Pick Auto-phase, Phase and the levels of Layer Transfer right on the ribbon. With Clean startup (Dyl-Settings > Overrides), the command line keeps only the useful lines once AutoCAD has started.

### New: A report to send when something goes wrong
Dyl-Diagnostics writes in one click a report of your setup, your settings and the drawing. Read it, then attach it to a report: nothing is sent without you.

### Change: More words known by the French dictionary
The French spell dictionary knows more words.

### Fix: Works in AutoCAD in French and other languages

### Fix: AutoCAD Architecture no longer freezes with auto-phase on
It could freeze on the first drawing opened.

### Fix: Quick Draw Gallery shows every group
The empty groups too.

## 1.0 - 2026-11-09

### New: The first release
About 40 DynALisp tools and over 100 tools by Lee Mac, each with its page in the docs, in one setup.
- Dyl-Suite: turn each command on or off, choose its aliases, open its docs.
- Dyl-Settings: every setting in one place, from the drawings to the display.
- Dyl-UserFiles: your edits survive every update, and move to another computer with Export and Import settings.
- Dyl-Info: tells you when a new version is out and installs it when AutoCAD closes.
