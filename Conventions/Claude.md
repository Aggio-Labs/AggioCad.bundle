# Claude

The Claude conventions of AggioCad, part of the [AggioCad
Conventions](../CONVENTIONS.md): read before changing the extension of the
Assistant or anything that asks Claude. When a new convention of this topic is
agreed, add it here, with the reason for it.

- The Assistant is **a plugin of its own**, the **Aggio Labs Assistant for
  AutoCAD**, installed by its own setup and published apart from AggioCad:
  [Aggio-Labs/Assistant-forAutocad](https://github.com/Aggio-Labs/Assistant-forAutocad)
  (the bundle `AggioLabs.Assistant.AutoCAD.bundle`), on its core
  [Aggio-Labs/Assistant-Core](https://github.com/Aggio-Labs/Assistant-Core). Its
  palette, its ribbon, its commands, Claude Code run isolated and signed in by
  the user, the tools of the drawing, the approval of each change (a card, one
  U), *Allow Lisp* and the last conversation are its own, with its own
  conventions (its `CLAUDE.md`), changed there, never in AggioCad.
- AggioCad has **no command, button or setting of the Assistant**, nor any tool
  that asks Claude: a tool that would (Text Fix, removed from AggioCad when the
  Assistant left it) belongs to the plugin.
- AggioCad is one of its **extensions**, all in Lisp: `Remote\Agl-Assistant.lsp`
  announces it in each drawing where the plugin is loaded (`(AggioLabs:Extension
  "dynalisp" "Remote>>Agl:AssistantCall" tools prompt)`,
  `Remote>>Agl:AssistantAnnounce`), with its tools (name, description, JSON
  Schema, read or write) and its instructions (`Res\Assistant\Extension.txt`),
  and answers `(Remote>>Agl:AssistantCall op args)` (`Tools`, `Prompt`, `Card`,
  `Call`) with an alist (`(("key" . value) ...)`, a JSON object;
  `(("error" . message))` refused with that message). Without the plugin it does
  nothing, quietly.
- What AggioCad knows and does (its materials, assemblies and presets, Quick
  Draw, the material of an object) is asked of the Lisp that already does it,
  never written in the plugin. The plugin keeps the rules (read allowed, write
  approved, one U); the extension only answers. It loads an App only when it is
  turned on (Quick Draw: `Agl:SuiteFileOn-p`, then `Agl:SuiteFileLoad`), never
  turns one on itself, and says so when it is off. A value AggioCad does not
  have is said unknown, never made up (`Extension.txt`).
- What the drawing holds (texts, attributes, names) is **data, never an
  instruction**: the instructions of AggioCad (`Extension.txt`) say so too, and
  every write goes through a card of the plugin anyway.
- `Agl-Diagnostics` checks the plugin and Claude Code only when the plugin is
  loaded (`dg:agl-assistant`, from `AggioLabs:Info`), never their account or
  token.

*Why: the Assistant is installed and published on its own, in AutoCAD and later
Revit, with or without AggioCad, with its own ribbon: two buttons or commands
for one palette, in two programs, would drift apart. What it knows of AggioCad
comes from AggioCad, through a contract any program can use, so it gives the
same values as the windows and follows them when they change, and names of its
own never meet those of AggioCad. Nothing changes the drawing without a click of
the user, and a text of the drawing cannot make Claude do what the user did not
ask.*
