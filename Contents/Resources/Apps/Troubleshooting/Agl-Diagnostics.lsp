;; Agl-Diagnostics - Reports what AggioCad, AutoCAD and the drawing are doing, to find a problem
;; Copyright (C) 2026  Samuel Martineau
;;
;; This program is free software: you can redistribute it and/or modify
;; it under the terms of the GNU General Public License as published by
;; the Free Software Foundation, either version 3 of the License, or
;; (at your option) any later version.
;;
;; This program is distributed in the hope that it will be useful,
;; but WITHOUT ANY WARRANTY; without even the implied warranty of
;; MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
;; GNU General Public License for more details.
;;
;; You should have received a copy of the GNU General Public License
;; along with this program.  If not, see <https://www.gnu.org/licenses/>.
;;
;;-------------------------=={ End of Licence }==------------------------;;

;;  Each section (dg:sections) checks one part and adds its lines to the report: what it
;;  found, and the problems ("[!]" lines, also listed at the top of the report). A section
;;  run alone writes %TEMP%\DynALisp Diagnostics\<section>.txt and opens it in the text
;;  editor; Agl-Diagnostics runs them all into a DynALisp Report <date> folder of %TEMP%,
;;  with the DynALisp settings and the User folder, zips it, and offers to open a GitHub
;;  issue on the releases repository (*agl:relrepo*) to send it. Nothing is printed on the
;;  command line but what to do next.
;;
;;  The reports never hold the user's profile folder, user name or computer name: they are
;;  replaced by %USERPROFILE%, %USERNAME% and %COMPUTERNAME% (dg:anon), since the issue is
;;  public.
;;
;;  The startup keeps what it did for these reports (dyl:startup in AggioCad.mnl):
;;  *agl:startms*, *agl:startwarn*, *agl:startnote*, *agl:loaderrs*, *agl:loadtimes*.
;;  A tool that adds a startup step, a reactor, a data file or a setting adds its check here.

(vl-load-com)

;;-------------------------=={ Report }==------------------------;;

;;;  dg:out   - lines of the report, last first
;;;  dg:probs - problems found ("Section: text"), last first
;;;  dg:sect  - the section running
(defun dg:str (x)
  (cond
    ((= 'STR (type x)) x)
    ((null x) "-")
    ((vl-princ-to-string x))
  )
)

;;; Add the line s to the report (dg:out, last first).
(defun dg:add (s) (setq dg:out (cons s dg:out)))
;;; Add the line "k: v" to the report, v as a text (dg:str).
(defun dg:kv (k v) (dg:add (strcat "  " k ": " (dg:str v))))
;;; Add the heading of a part of a section to the report.
(defun dg:sub (s) (dg:add (strcat "  -- " s)))
;;; Add an item of a list to the report, x as a text (dg:str).
(defun dg:item (s) (dg:add (strcat "     " (dg:str s))))
;;; Add a note [i] to the report: something worth knowing, not a problem.
(defun dg:note (s) (dg:add (strcat "  [i] " s)))

;;;  A problem: in its section, and in the list at the top of the report:
(defun dg:bad (s)
  (setq dg:probs (cons (strcat dg:sect ": " s) dg:probs))
  (dg:add (strcat "  [!] " s))
)

;;;  Run a check f (a function without arguments): an error is reported and the next
;;;  checks run:
(defun dg:try (f / r)
  (if (vl-catch-all-error-p (setq r (vl-catch-all-apply f nil)))
    (dg:bad (strcat "check " (dg:str f) " stopped: " (vl-catch-all-error-message r)))
  )
)

;;; Return the number n on two digits ("07").
(defun dg:pad (n) (if (< n 10) (strcat "0" (itoa n)) (itoa n)))

;;; Return the date and time now ("2026-11-13 14:05:22").
(defun dg:now () (menucmd "M=$(edtime,$(getvar,date),YYYY-MO-DD HH:MM:SS)"))

;;;  Date of a file ("2026-11-13 14:05"), nil when it is missing:
(defun dg:date (f / tm)
  (if (setq tm (vl-file-systime f))
    (strcat (itoa (nth 0 tm)) "-" (dg:pad (nth 1 tm)) "-" (dg:pad (nth 3 tm)) " " (dg:pad (nth 4 tm)) ":"
            (dg:pad (nth 5 tm))
    )
  )
)

;;;  str with every old replaced by new, ignoring case:
(defun dg:repl (str old new / u o p i)
  (if (and str old (/= "" old))
    (progn
      (setq u (strcase str)
            o (strcase old)
            i 0
      )
      (while (setq p (vl-string-search o u i))
        (setq str (strcat (substr str 1 p) new (substr str (+ p 1 (strlen old))))
              u   (strcat (substr u 1 p) (strcase new) (substr u (+ p 1 (strlen old))))
              i   (+ p (strlen new))
        )
      )
    )
  )
  str
)

;;;  str without the profile folder (also its short form, C:\Users\SMARTI~1), the user
;;;  name and the computer name:
(defun dg:anon (str / tmp p)
  (setq str (dg:repl str (getenv "USERPROFILE") "%USERPROFILE%"))
  (if (and (setq tmp (getenv "TEMP")) (setq p (vl-string-search "\\APPDATA\\" (strcase tmp))))
    (setq str (dg:repl str (substr tmp 1 p) "%USERPROFILE%"))
  )
  (foreach v '("USERNAME" "COMPUTERNAME")
    (if (and (setq tmp (getenv v)) (< 2 (strlen tmp))) (setq str (dg:repl str tmp (strcat "%" v "%"))))
  )
  str
)

;;;  Write lines to the file pth (UTF-8 when AutoCAD can), anonymized. Returns pth, nil
;;;  when it could not be written:
(defun dg:write (pth lines / f)
  (if (vl-catch-all-error-p (setq f (vl-catch-all-apply 'open (list pth "w" "utf8")))) (setq f (open pth "w")))
  (if f
    (progn
      (foreach l lines (write-line (dg:anon l) f))
      (close f)
      pth
    )
  )
)

;;;  Lines of a text file (at most n, nil: all), nil when it cannot be read:
(defun dg:lines (file n / des s lst)
  (if (and file (findfile file) (setq des (open file "r")))
    (progn
      (while (and (setq s (read-line des)) (or (not n) (< (length lst) n))) (setq lst (cons s lst)))
      (close des)
      (reverse lst)
    )
  )
)

;;;  Open a file, folder or URL in its default program (a .txt in the text editor):
(defun dg:open (target / sh)
  (if (setq sh (vlax-create-object "Shell.Application"))
    (progn
      (vl-catch-all-apply 'vlax-invoke-method (list sh 'ShellExecute target "" "" "open" 1))
      (vlax-release-object sh)
    )
  )
)

;;;  Run a command line hidden and wait for it. Returns its exit code, nil on an error:
(defun dg:run (cmd / sh r)
  (if (setq sh (vlax-create-object "WScript.Shell"))
    (progn
      (setq r (vl-catch-all-apply 'vlax-invoke-method (list sh 'Run cmd 0 :vlax-true)))
      (vlax-release-object sh)
      (if (not (vl-catch-all-error-p r)) r)
    )
  )
)

;;;  Every file of dir and its sub-folders matching pat (the .git folder skipped):
(defun dg:files (dir pat / lst)
  (foreach f (vl-directory-files dir pat 1) (setq lst (cons (strcat dir "\\" f) lst)))
  (foreach s (vl-remove-if '(lambda (x) (member x '("." ".." ".git"))) (vl-directory-files dir nil -1))
    (setq lst (append lst (dg:files (strcat dir "\\" s) pat)))
  )
  lst
)

;;;  path relative to root when it is under it:
(defun dg:rel (path root)
  (if (and root (= (strcase (strcat root "\\")) (strcase (substr path 1 (1+ (strlen root))))))
    (substr path (+ 2 (strlen root)))
    path
  )
)

;;; Return the parts of str cut at del, the empty ones left out (nil or "" gives nil).
(defun dg:split (str del) (vl-remove "" (Agl:LM:str->lst (cond (str) ("")) del)))

;;;  The command name of a Startup Suite or alias name, without C: and in capitals:
(defun dg:cmd (s)
  (setq s (strcase s))
  (if (= "C:" (substr s 1 2)) (substr s 3) s)
)

;;; Return the AutoCAD application object.
(defun dg:acad () (vlax-get-acad-object))
;;; Return the active document.
(defun dg:doc () (vla-get-ActiveDocument (vlax-get-acad-object)))

;;-------------------------=={ Shared facts }==------------------------;;

;;;  Name and version of an application bundle folder (its PackageContents.xml):
(defun dg:pkg (dir / txt)
  (if (setq txt (dg:lines (strcat dir "\\PackageContents.xml") 40))
    (progn
      (setq txt (apply 'strcat (mapcar '(lambda (l) (strcat l " ")) txt)))
      (list (Agl:InfoAfter txt " Name=") (Agl:InfoAfter txt "AppVersion="))
    )
  )
)

;;;  The folders AutoCAD loads application bundles from:
(defun dg:pluginroots ()
  (vl-remove-if-not
    'vl-file-directory-p
    (mapcar '(lambda (v) (strcat (cond ((getenv v)) ("?")) "\\Autodesk\\ApplicationPlugins"))
            '("APPDATA" "ProgramData" "ProgramFiles")
    )
  )
)

;;;  Every application bundle installed: (path ...):
(defun dg:bundles (/ lst)
  (foreach r (dg:pluginroots)
    (foreach b (vl-remove-if '(lambda (x) (member x '("." ".."))) (vl-directory-files r nil -1))
      (setq lst (cons (strcat r "\\" b) lst))
    )
  )
  (reverse lst)
)

;;;  The registry key of this AutoCAD (HKEY_CURRENT_USER\...\R26.0\ACAD-A104:409):
(defun dg:prodkey ()
  (if vlax-user-product-key (vlax-user-product-key) (vlax-product-key))
)

;;;  Name of this AutoCAD product (AutoCAD Architecture 2027...):
(defun dg:product ()
  (cond
    ((vl-registry-read (strcat "HKEY_LOCAL_MACHINE\\" (vlax-product-key)) "ProductName"))
    ((vla-get-Name (dg:acad)))
  )
)

;;;  The Lisp files of the AutoCAD Startup Suite (APPLOAD) of the active profile:
(defun dg:apploads (/ key n lst f)
  (setq key (strcat "HKEY_CURRENT_USER\\" (dg:prodkey) "\\Profiles\\" (getvar "CPROFILE") "\\Dialogs\\Appload\\Startup"))
  (if (setq n (vl-registry-read key "NumStartup"))
    (progn
      (setq n (if (= 'STR (type n)) (atoi n) n))
      (repeat n
        (if (setq f (vl-registry-read key (strcat (itoa n) "Startup"))) (setq lst (cons f lst)))
        (setq n (1- n))
      )
    )
  )
  lst
)

;;;  The DynALisp command names (commands of the Startup Suite and aliases), capitals:
(defun dg:dylnames (/ rows lst)
  (setq rows (vl-catch-all-apply 'Agl:Suite '(nil)))
  (if (listp rows)
    (foreach r rows
      (if (/= "" (nth 1 r)) (setq lst (cons (dg:cmd (nth 1 r)) lst)))
    )
  )
  (foreach a (Agl:AliasRead) (setq lst (cons (car a) lst)))
  lst
)

;;;  Entries of the draw order table of a block (model space, a layout), nil when none:
(defun dg:sortn (blk / s n)
  (if (not (vl-catch-all-error-p
             (setq s (vl-catch-all-apply 'vla-Item (list (vla-GetExtensionDictionary blk) "ACAD_SORTENTS")))
           )
      )
    (progn
      (setq n 0)
      (foreach p (entget (vlax-vla-object->ename s)) (if (= 331 (car p)) (setq n (1+ n))))
      n
    )
  )
)

;;-------------------------=={ DynALisp }==------------------------;;

;;;  The git clone: "branch main, commit 1a2b3c4d5e", nil when it is not one:
(defun dg:git (/ head ref sha)
  (if (and (Agl:InfoGit-p) (setq head (car (dg:lines (strcat *agl:repo "\\.git\\HEAD") 1))))
    (if (= "ref: " (substr head 1 5))
      (progn
        (setq ref (substr head 6)
              sha (car (dg:lines (strcat *agl:repo "\\.git\\" (vl-string-translate "/" "\\" ref)) 1))
        )
        (if (not sha)
          (foreach l (dg:lines (strcat *agl:repo "\\.git\\packed-refs") nil)
            (if (and (< 41 (strlen l)) (= ref (substr l 42))) (setq sha (substr l 1 40)))
          )
        )
        (strcat "branch " (if (= "refs/heads/" (substr ref 1 11)) (substr ref 12) ref)
                ", commit " (if sha (substr sha 1 10) "?")
        )
      )
      (strcat "detached, commit " (substr head 1 10))
    )
  )
)

;;; The section AggioCad of the report: the install, the startup of this drawing, the modules,
;;; the Assistant, the sheet sets, the converted units and the developer mode, each check run
;;; apart (dg:try).
(defun dg:s-aggiocad ()
  (dg:try 'dg:dyl-install)
  (dg:try 'dg:dyl-startup)
  (dg:try 'dg:dyl-modules)
  (dg:try 'dg:agl-assistant)
  (dg:try 'dg:dyl-sheetsets)
  (dg:try 'dg:dyl-convunits)
  (dg:try 'dg:agl-developer)
)

;;;  Developer mode (Agl-Settings, DynalispDeveloper, Agl:DeveloperSet of AggioCad.mnl): the
;;;  AggioDevs tab (AggioDevs.cuix, menu group AGGIODEVS, shown or hidden by Developer.cs of
;;;  AggioCad.Ribbon.dll) and the folder of AggioCad in TRUSTEDPATHS (kept once the mode is off):
(defun dg:agl-developer (/ st)
  (dg:sub "Developer mode")
  (dg:kv "Developer mode" (if (Agl:DeveloperOn-p) "on" "off"))
  (if (menugroup "AGGIODEVS")
    (dg:kv "Menu" "AggioDevs.cuix loaded")
    (dg:bad "The AggioDevs menu (AggioDevs.cuix) is not loaded: no AggioDevs tab in the Developer mode")
  )
  (cond
    ((not Agl:RibbonDeveloper)
     (if (Agl:DeveloperOn-p)
       (dg:bad (strcat "Developer mode is on, but " (dg:dll "AggioCad.Ribbon.dll") " is not loaded: the AggioDevs tab is shown as AutoCAD left it"))
     )
    )
    ((wcmatch (setq st (Agl:RibbonDeveloper)) "*not found*,error*")
     (if (Agl:DeveloperOn-p) (dg:bad (strcat "AggioDevs tab: " st)) (dg:note (strcat "AggioDevs tab: " st)))
    )
    ((dg:kv "AggioDevs tab" st))
  )
  (cond
    ((Agl:DeveloperTrusted-p) (dg:kv "Trusted folder" "AggioCad and its sub-folders (TRUSTEDPATHS)"))
    ((Agl:DeveloperOn-p)
     (dg:bad "Developer mode is on, but the folder of AggioCad is not in TRUSTEDPATHS: AutoCAD may ask before loading its files (a drawing opened adds it, or says why it cannot)")
    )
  )
)

;;;  The Assistant, the Aggio Labs Assistant for AutoCAD, a plugin installed on its own, runs
;;;  Claude Code, installed and signed in by the user; DynALisp is its extension (Remote\Dyl-
;;;  Assistant.lsp) and has no command of its own for it. Checked only when the plugin is
;;;  loaded (AggioLabs:Info runs Claude Code twice, a second or two).
;;;  Never the account or a token: whether it is signed in, and how, and whether the server of
;;;  the tools of the drawing listens (its port, never its token); Allow Lisp, the setting of
;;;  the plugin; whether DynALisp gave it its tools (the extension dynalisp).
;;;  A value of AggioLabs:Info, "" when missing (an older plugin, or
;;;  an empty text that reached the Lisp as nil):
(defun dg:ci (key info) (cond ((cdr (assoc key info))) ("")))

;;; The Assistant (AggioLabs:Info of its plugin, when it is loaded): Claude Code installed or
;;; not, its version and its folders.
(defun dg:agl-assistant (/ info v)
  (if AggioLabs:Info
    (progn
      (dg:sub "Assistant")
      (cond
        ((= "" (dg:ci "path" (setq info (AggioLabs:Info))))
         (dg:note "Claude Code is not installed: the Assistant palette (AGLBASSISTANT) offers to install it")
        )
        (T
         (dg:kv "Claude Code" (dg:ci "path" info))
         (if (= "" (setq v (dg:ci "version" info)))
           (dg:bad "Claude Code does not run: install it again (AGLBASSISTANT)")
           (dg:kv "Claude Code version" v)
         )
         (cond
           ((not (assoc "loggedIn" info)) (dg:note "Claude Code did not say whether it is signed in"))
           ((= "1" (cdr (assoc "loggedIn" info)))
            (dg:kv "Signed in" (strcat "yes (" (dg:ci "authMethod" info) ")"))
           )
           ((dg:note "Claude Code is not signed in: Sign in in the Assistant palette"))
         )
         ;;  the server of the tools of the drawing, started by the first message of the palette:
         (if (/= "" (setq v (dg:ci "server" info)))
           (dg:kv "Drawing tools" (strcat "listening on 127.0.0.1:" v))
           (dg:kv "Drawing tools" "not started (the palette starts them with its first message)")
         )
         ;;  the extension of DynALisp (Remote\Agl-Assistant.lsp: the materials, presets, actions),
         ;;  announced to the plugin:
         (cond
           ((not Remote>>Agl:AssistantCall)
            (dg:bad "Remote\\Agl-Assistant.lsp is not loaded: the Assistant cannot read the materials, assemblies and presets")
           )
           ((not (member "dynalisp" (Remote>>Agl:AssistantSplit (vl-string-translate "," " " (dg:ci "extensions" info)))))
            (dg:note "The tools of AggioCad are not given to the Assistant yet: the next drawing opened gives them")
           )
           ((dg:kv "AggioCad tools" "given to the Assistant"))
         )
         (dg:kv "Allow Lisp" (if (= "1" (dg:ci "lisp" info)) "on (run_lisp asks for each code)" "off"))
         ;;  the Lisp side of the plugin (AggioLabs.Assistant.lsp, loaded in each drawing):
         (if (not AggioLabs:Eval)
           (dg:bad "AggioLabs.Assistant.lsp is not loaded in this drawing: the Assistant cannot run AutoLISP (run_lisp)")
         )
        )
      )
      ;;  Claude Code bills ANTHROPIC_API_KEY instead of the subscription when it is set:
      (if (= "1" (dg:ci "apiKey" info))
        (dg:note "ANTHROPIC_API_KEY is set: Claude Code uses that API key (billed by the API), not the Claude subscription")
      )
    )
  )
)

;;;  Converted units (Agl-Settings, DynalispConvertedUnits, AggioCad.Properties.dll): what the
;;;  plugin did, the rows of the Properties palette not added as a problem:
(defun dg:dyl-convunits (/ st)
  (if (= "1" (getenv "DynalispConvertedUnits"))
    (progn
      (dg:sub "Converted units")
      (if (not Agl:ConvertedUnits)
        (dg:bad (strcat "Converted units is on, but " (dg:dll "AggioCad.Properties.dll") " is not loaded: the Properties palette shows no converted area or length"))
        (progn
          (setq st (vl-catch-all-apply 'Agl:ConvertedUnits nil))
          (cond
            ((vl-catch-all-error-p st) (dg:bad (strcat "Converted units: " (vl-catch-all-error-message st))))
            ((wcmatch st "on:*") (dg:kv "Rows" (substr st 5)))
            ((dg:bad (strcat "Converted units: the rows of the Properties palette were " st)))
          )
          (setq st (Agl:ConvertedUnitsRead))
          (dg:kv "Units" (strcat (cadr st) ", " (caddr st) ", precision " (if (= "" (cadddr st)) "of the drawing" (cadddr st))))
        )
      )
    )
  )
)

;;;  Scaled lineweights (Display of Agl-Settings, DynalispScaledLineweights, applied while
;;;  Display is on, AggioCad.Lineweights.dll): what the plugin draws, the DLL not loaded as a
;;;  problem. Why one object is as wide as it is: (Agl:ScaledLineweights "Explain" handle).
(defun dg:agl-lineweights (/ k st)
  (if (setq k (Agl:ScaledLineweightsRead))
    (progn
      (dg:sub "Scaled lineweights")
      (cond
        ((/= "1" (getenv "DynalispDisplayOn")) (dg:note (strcat "Scaled lineweights is " k ", but Display is off: AutoCAD shows the lineweights")))
        ((not Agl:ScaledLineweights)
         (dg:bad (strcat "Scaled lineweights is on, but " (dg:dll "AggioCad.Lineweights.dll") " is not loaded: AutoCAD shows the lineweights"))
        )
        ((vl-catch-all-error-p (setq st (vl-catch-all-apply 'Agl:ScaledLineweights nil)))
         (dg:bad (strcat "Scaled lineweights: " (vl-catch-all-error-message st)))
        )
        ((wcmatch st "not added*") (dg:bad (strcat "Scaled lineweights: " st)))
        ((dg:kv "Drawn" st))
      )
      (if (= 1 (getvar "LWDISPLAY")) (dg:note "LWDISPLAY is on: the objects Scaled lineweights does not draw (texts, solid fills) show their lineweight in pixels"))
    )
  )
)

;;;  Display colors (Display of Agl-Settings, DynalispDisplayColors, applied while Display is
;;;  on, AggioCad.DisplayColors.dll): the mode the objects are shown in and where its colours
;;;  come from, the DLL not loaded or the overrule not added as a problem.
(defun dg:agl-displaycolors (/ k st)
  (if (setq k (Agl:DisplayColorsRead))
    (progn
      (dg:sub "Display colors")
      (cond
        ((/= "1" (getenv "DynalispDisplayOn")) (dg:note (strcat "Display colors is " k ", but Display is off: the objects show their own colors")))
        ((not Agl:DisplayColors)
         (dg:bad (strcat "Display colors is on, but " (dg:dll "AggioCad.DisplayColors.dll") " is not loaded: the objects show their own colors"))
        )
        ((vl-catch-all-error-p (setq st (vl-catch-all-apply 'Agl:DisplayColors nil)))
         (dg:bad (strcat "Display colors: " (vl-catch-all-error-message st)))
        )
        ((wcmatch st "not added*") (dg:bad (strcat "Display colors: " st)))
        ((dg:kv "Shown" st))
      )
    )
  )
)

;;;  Reopen sheet sets (Agl-Settings, DynalispSheetSetReopen, SheetSets.cs of
;;;  AggioCad.Startup.dll): what the plugin did at startup, the sheet sets remembered
;;;  (DynalispSheetSets), each one not found as a problem, and those open in the manager now:
(defun dg:dyl-sheetsets (/ lst open)
  (if (Agl:SheetSetsOn-p)
    (progn
      (dg:sub "Reopen sheet sets")
      (if (not Agl:SheetSets)
        (dg:bad (strcat "Reopen sheet sets is on, but " (dg:dll "AggioCad.Startup.dll") " is not loaded: no sheet set is remembered or opened again"))
        (progn
          (dg:kv "Startup" (Agl:SheetSets))
          (setq lst  (vl-remove "" (Agl:LM:str->lst (cond ((getenv "DynalispSheetSets")) ("")) "|"))
                open (Agl:SheetSets "Open")
          )
          (dg:kv "Remembered" (itoa (length lst)))
          (foreach f lst
            (if (findfile f)
              (dg:item f)
              (dg:bad (strcat "Sheet set remembered but not found (dropped at the next startup): " f))
            )
          )
          (dg:kv "Open in the Sheet Set Manager" (itoa (length open)))
          (foreach f open (dg:item f))
        )
      )
    )
  )
)

;;;  T in AutoCAD 2027 and later (R26.0), which loads the .NET 10 build of the plugins:
(defun dg:net10-p () (>= (atof (getvar "ACADVER")) 26.0))

;;;  The path of a plugin AutoCAD loads, for the report: Resources\Net10\<name> in AutoCAD
;;;  2027 and later, Resources\<name> in 2025 and 2026 (PackageContents.xml):
(defun dg:dll (name) (strcat "Resources\\" (if (dg:net10-p) "Net10\\" "") name))

;;; The install of AggioCad: its version, the latest release, the git clone it runs from (its
;;; branch and commit), the What's New shown and the ribbon.
(defun dg:dyl-install (/ git ver lst res wnf wnv wnk rbn)
  (setq ver (Agl:InfoVersion))
  (dg:kv "Version" ver)
  (dg:kv "Latest release"
         (cond
           ((eq 'NONE *agl:latest*) "not found (offline?)")
           (*agl:latest*)
           ("not checked in this drawing (Agl-Info checks it)")
         )
  )
  (dg:kv "Installed" (if (setq git (dg:git)) (strcat "git clone, " git) "with the setup"))
  (dg:kv "Folder" *agl:repo*)
  ;;  The docs open on the website, from the list of its pages (Resources\DocsPages.txt,
  ;;  Agl:DocsPages); without it, only the pages of a git clone open:
  (if Agl:DocsPages
    (if (Agl:DocsPages)
      (dg:kv "Docs" (strcat *agl:docsweb* " (" (itoa (length (Agl:DocsPages))) " pages)"))
      (dg:bad "Resources\\DocsPages.txt is missing: the Open Docs buttons find only the pages of a git clone")
    )
  )
  ;;  The language of DynALisp, its docs (Language in Agl-Settings, Agl:Lang):
  (if Agl:Lang
    (dg:kv "Docs language"
           (strcat (Agl:Lang) (if (getenv "DynalispLanguage") "" " (not set: the language of AutoCAD)"))
    )
  )
  ;;  What's New (CHANGELOG.md, and its copy in the language of DynALisp: Agl:InfoFiles of
  ;;  the Info region) has the section of this version, shown after an update:
  (if Agl:InfoFiles
    (cond
      ((not (car (setq wnf (Agl:InfoFiles)))) (dg:bad "CHANGELOG.md is missing: What's New of Agl-Info shows nothing"))
      ((progn
         (setq wnv (mapcar '(lambda (v) (Agl:InfoVerOf (car v))) (Agl:InfoParse (Agl:InfoLines (car wnf)))))
         (not (member (strcase ver) wnv))
       )
       (dg:note (strcat "What's New (CHANGELOG.md) has no section for version " ver))
      )
      ((and (Agl:DocsLang) (not (cadr wnf)))
       (dg:note (strcat "What's New has no copy in " (Agl:Lang) " (CHANGELOG." (Agl:DocsLang) ".md): shown in English"))
      )
      ((dg:kv "What's New" (strcat (itoa (length wnv)) " versions" (if (cadr wnf) (strcat ", in " (Agl:Lang)) ""))))
    )
  )
  ;;  Each change of What's New names its kind (### New:, Change: or Fix:, Agl:InfoKind),
  ;;  which the window shows it under:
  (if (and Agl:InfoKind
           (car wnf)
           (< 0
              (setq wnk (apply '+
                               (mapcar '(lambda (v) (length (vl-remove-if '(lambda (c) (nth 5 c)) (cdr v))))
                                       (Agl:InfoParse (Agl:InfoLines (car wnf)))
                               )
                        )
              )
           )
      )
    (dg:note (strcat "What's New (CHANGELOG.md) has " (itoa wnk) " changes without their kind (New, Change or Fix): shown last"))
  )
  ;;  DynALisp 2.0 runs in AutoCAD 2025 and later (1.x in an older one), with the .NET 8
  ;;  plugins in AutoCAD 2025 and 2026 and the .NET 10 ones (Net10) from 2027 (dg:dll):
  (if (< (atof (getvar "ACADVER")) 25.0)
    (dg:bad "AggioCad needs AutoCAD 2025 or later: install DynALisp 1.x in this AutoCAD")
    (dg:kv "Plugins" (if (dg:net10-p) ".NET 10 (Resources\\Net10, AutoCAD 2027 and later)" ".NET 8 (Resources, AutoCAD 2025 and 2026)"))
  )
  ;;  The ribbon, in the language of the AutoCAD installed (Agl:LangDefault, its key), is
  ;;  translated by AggioCad.Ribbon.dll:
  (if Agl:LangDefault
    (dg:kv "Ribbon language" (strcat (Agl:LangDefault) " (the language of AutoCAD)"))
  )
  (if (and Agl:LangAcad (/= "en" (Agl:LangAcad)) (not Agl:RibbonLang))
    (dg:bad (strcat "The ribbon stays in English: " (dg:dll "AggioCad.Ribbon.dll") " is not loaded (blocked by SECURELOAD, missing, or failed to load: see the command line at startup)"))
  )
  ;;  The windows of DynALisp (Agl-Settings...) are shown by AggioCad.Windows.dll (the
  ;;  Windows region of AggioCad.mnl):
  (if (not Agl:Window)
    (dg:bad (strcat "The windows of AggioCad cannot open: " (dg:dll "AggioCad.Windows.dll") " is not loaded (blocked by SECURELOAD, missing, or failed to load: see the command line at startup)"))
  )
  ;;  The data files (layer keys, materials, presets, assemblies...) are read once per session
  ;;  by AggioCad.Core.dll (Agl:Data, Installer\Core), shared by every drawing; without it,
  ;;  each drawing reads them again in Lisp (Remote>>Agl:CsvReadLisp):
  (if Agl:Data
    (if Agl:DataInfo
      ((lambda (i)
         (dg:kv "Data files"
                (strcat (itoa (cdr (assoc "Files" i))) " kept for the session, "
                        (itoa (cdr (assoc "Reads" i))) " read(s) in "
                        (rtos (cdr (assoc "ReadMs" i)) 2 1) " ms, "
                        (itoa (cdr (assoc "Hits" i))) " given again unread (" (dg:dll "AggioCad.Core.dll") ")"
                )
         )
       )
        (Agl:DataInfo)
      )
    )
    (dg:bad (strcat "Each drawing reads the data files again, slower: " (dg:dll "AggioCad.Core.dll") " is not loaded (blocked by SECURELOAD, missing, or failed to load: see the command line at startup)"))
  )
  ;;  The tabs in .NET (Agl:AsmWindow, Agl:HatchWindow, Agl:MatWindow, Agl:ShapeWindow,
  ;;  Agl:QuickDrawWindow of AggioCad.Windows.dll)
  ;;  read their data with AggioCad.Core.dll: they open only with both (a DLL left from before,
  ;;  a pull made with AutoCAD open, has no Agl:HatchWindow):
  (foreach x '(("The Assembly Presets" Agl:AsmWindow Agl:AsmTabPats)
               ("The Hatch Presets" Agl:HatchWindow Agl:PresetTabPats)
               ("The Materials" Agl:MatWindow Agl:PresetTabPats)
               ("Quick Shape" Agl:ShapeWindow Agl:PresetTabPats)
               ("Quick Draw" Agl:QuickDrawWindow Agl:PresetTabPats)
              )
    (if (and Agl:Window (not (and (eval (cadr x)) (eval (caddr x)))))
      (dg:bad (strcat (car x) " cannot open: "
                      (dg:dll (if (eval (cadr x)) "AggioCad.Core.dll" "AggioCad.Windows.dll"))
                      " is not loaded or is older than AggioCad (close AutoCAD, then git checkout -- the DLL)"
              )
      )
    )
  )
  ;;  The tool palette (Agl-ToolPalette) shows the tool catalogs (Res\Catalogs, read by
  ;;  AggioCad.Core.dll, the palette set of AggioCad.Windows.dll): a DLL older than AggioCad
  ;;  has no Agl:CatalogRun or Agl:ToolPalette; each problem of the catalogs is listed:
  (cond
    ((not Agl:Data))
    ((not (and Agl:CatalogRun Agl:ToolPalette))
     (dg:bad (strcat "The tool palette cannot open: "
                     (dg:dll (if Agl:CatalogRun "AggioCad.Windows.dll" "AggioCad.Core.dll"))
                     " is not loaded or is older than AggioCad (close AutoCAD, then git checkout -- the DLL)"
             )
     )
    )
    (T
     ((lambda (bad)
        (dg:kv "Tool catalogs" (if bad (strcat (itoa (length bad)) " problem(s)") "no problem"))
        (foreach x bad (dg:bad (strcat "Tool catalogs: " x)))
      )
       (Agl:CatalogProblems *agl:contents)
     )
    )
  )
  ;;  The rows Component and Size of the Properties palette (AggioCad.Properties.dll), which
  ;;  change the size of a component drawn (Agl:ComponentSize):
  (cond
    ((not Agl:ComponentRows)
     (dg:bad (strcat "The Properties palette cannot show the size of a component: "
                     (dg:dll "AggioCad.Properties.dll")
                     " is not loaded or is older than AggioCad (close AutoCAD, then git checkout -- the DLL)"
             )
     )
    )
    ((not (wcmatch (Agl:ComponentRows) "on:*"))
     (dg:bad (strcat "The Properties palette cannot show the size of a component: " (Agl:ComponentRows)))
    )
  )
  ;;  The simulation of a 2D detail (Agl-Simulation) reads the detail with
  ;;  AggioCad.Simulation.dll:
  (if (not Agl:SimulationRead)
    (dg:bad (strcat "The simulation of a 2D detail cannot read a zone: " (dg:dll "AggioCad.Simulation.dll") " is not loaded (blocked by SECURELOAD, missing, or failed to load: see the command line at startup)"))
  )
  (if (not (vl-some '(lambda (r) (= (strcase r) (strcase (vl-filename-directory *agl:repo))))
                    (dg:pluginroots)
           )
      )
    (dg:bad "AggioCad is not in an ApplicationPlugins folder of AutoCAD")
  )
  (if (/= (getenv "DynalispLastVersion") ver)
    (dg:note (strcat "Last version run: " (dg:str (getenv "DynalispLastVersion"))))
  )
  ;;  Another AggioCad, or a DynALisp of before (DYLB.txt), would load its own files and commands over these ones:
  (foreach b (dg:bundles)
    (if (and (/= (strcase b) (strcase *agl:repo)) (or (findfile (strcat b "\\Contents\\Resources\\AGLB.txt")) (findfile (strcat b "\\Contents\\Resources\\DYLB.txt"))))
      (dg:bad (strcat "Another AggioCad or DynALisp is installed: " b))
    )
  )
  (if (/= (strcase (vl-filename-directory (cond ((findfile "AGLB.txt")) ("?")))) (strcase *agl:resources))
    (dg:bad (strcat "The support path finds the AGLB.txt of another folder: " (dg:str (findfile "AGLB.txt"))))
  )
  (if (menugroup "DYNALISP")
    (dg:kv "Menu" "AggioCad.cuix loaded")
    (dg:bad "The AggioCad menu (AggioCad.cuix) is not loaded: no ribbon tab")
  )
  ;;  The tab of each module that has one (the Ribbon line of its Module.csv), its menu group
  ;;  the name of its CUIx in capitals (Installer\Ribbon\BuildRibbon.py):
  (foreach m (cdr *agl:modules*)
    (if (setq rbn (Agl:ModuleGet (car m) "Ribbon"))
      (if (menugroup (strcase (vl-filename-base rbn)))
        (dg:kv "Menu" (strcat rbn " loaded (tab " (Agl:ModuleGet (car m) "Title") ")"))
        (dg:bad (strcat "The menu of the module " (car m) " (" rbn ") is not loaded: no "
                        (Agl:ModuleGet (car m) "Title") " tab"
                )
        )
      )
    )
  )
  (if (findfile (strcat *agl:repo "\\Import-Settings.txt"))
    (dg:note "Import-Settings.txt waits to be imported by the next startup")
  )
  (setq lst (if (vl-file-directory-p *agl:user) (dg:files *agl:user "*")))
  (dg:kv "User folder" (if lst (strcat (itoa (length lst)) " file(s) of your own") "none (every file is the default)"))
)

;;; The startup of this drawing: whether it ran, its time, and the time of each of its steps,
;;; the slowest first (Agl:StartupMark of AggioCad.mnl).
(defun dg:dyl-startup (/ lst tot)
  (dg:sub "Startup of this drawing")
  (dg:kv "Started" (if *agl:started* "yes" "no"))
  (if (not *agl:started*) (dg:bad "The AggioCad startup did not run in this drawing (S::STARTUP replaced?)"))
  (dg:kv "Time" (if *agl:startms* (strcat (itoa *agl:startms*) " ms") "not recorded"))
  ;;  Each step of the startup, the slowest first (Agl:StartupMark of AggioCad.mnl; the
  ;;  clock of AutoCAD counts by about 16 ms):
  (if *agl:steptimes*
    (progn
      (dg:kv "Steps" "the slowest first (the clock counts by about 16 ms):")
      (foreach s (vl-sort *agl:steptimes* '(lambda (a b) (> (cdr a) (cdr b))))
        (if (< 0 (cdr s)) (dg:item (strcat (itoa (cdr s)) " ms  " (car s))))
      )
    )
  )
  (dg:kv "Commands / aliases" (strcat (dg:str *agl:cmdcount*) " / " (dg:str *agl:aliascount*)))
  (foreach w *agl:startwarn* (dg:bad (strcat "Startup: " w)))
  (foreach n *agl:startnote* (dg:note n))
  (foreach e (reverse *agl:loaderrs*) (dg:bad (strcat "Load error: " e)))
  (if *agl:loadtimes*
    (progn
      (setq tot (apply '+ (mapcar 'cdr *agl:loadtimes*))
            lst (vl-sort *agl:loadtimes* '(lambda (a b) (> (cdr a) (cdr b))))
      )
      (dg:kv "Remote and Reactor files"
             (strcat (itoa (length *agl:loadtimes*)) " loaded in " (itoa tot) " ms, the slowest:")
      )
      (repeat (min 5 (length lst))
        (dg:item (strcat (itoa (cdar lst)) " ms  " (caar lst)))
        (setq lst (cdr lst))
      )
    )
  )
  ;;  The last opening of the Manager in this drawing (a tab shown, another tab picked...),
  ;;  each of its steps the slowest first (Remote>>Agl:ManagerTimed of Remote\Agl-Manager.lsp),
  ;;  the rest the Lisp between them:
  (if *agl:mgrtotal*
    (progn
      (setq tot (apply '+ (mapcar 'cdr *agl:mgrtimes*)))
      (dg:kv "Manager, last opening"
             (strcat (itoa (cadr *agl:mgrtotal*)) " ms (tab " (dg:str (car *agl:mgrtotal*)) "), the slowest first:")
      )
      (foreach s (vl-sort (cons (cons "the Lisp between these steps" (- (cadr *agl:mgrtotal*) tot)) *agl:mgrtimes*)
                          '(lambda (a b) (> (cdr a) (cdr b)))
                 )
        (if (< 0 (cdr s)) (dg:item (strcat (itoa (cdr s)) " ms  " (car s))))
      )
    )
    (dg:kv "Manager" "not opened in this drawing yet")
  )
  ;;  The library modules (LeeMac, gileCAD), loaded only once an App of another module
  ;;  than Dynalisp needs them (Agl:LibsLoad of AggioCad.mnl):
  (if *agl:libmods*
    (dg:kv "Library modules"
           (strcat (Agl:LM:lst->str *agl:libmods* ", ")
                   (if *agl:libsloaded*
                     (strcat ": loaded in this drawing, in " (itoa (apply '+ (mapcar 'cdr *agl:libtimes*))) " ms")
                     ": not loaded in this drawing yet (on demand)"
                   )
           )
    )
  )
)

;;; The modules of Contents\Modules: their manifest (Module.csv), what was loaded of each, and
;;; a module of the user without a manifest.
(defun dg:dyl-modules (/ n)
  (dg:sub "Modules (Lisp files)")
  (if (not Agl:ModuleGet) (dg:bad "The manifests of the modules are not read (Agl:ModuleGet not defined)"))
  (foreach m (vl-remove-if '(lambda (x) (wcmatch x "*.*")) (vl-directory-files *agl:module nil -1))
    (cond
      ((not Agl:ModuleGet))
      ((not (findfile (strcat *agl:module "\\" m "\\Module.csv")))
       (dg:note (strcat m ": no Module.csv, loaded as a module of the user (its Remote at startup, its Apps given the libraries)"))
      )
      ((not (Agl:ModuleOn-p m))
       (dg:bad (strcat m ": not loaded, its Module.csv asks for host API " (Agl:ModuleGet m "MinHost")
                       " (this AggioCad: " (itoa *agl:api*) ")"
               )
       )
      )
    )
    (dg:item
      (strcat m
              (if Agl:ModuleGet
                (strcat " (" (Agl:ModuleGet m "Title")
                        (if (= "1" (Agl:ModuleGet m "Library")) ", library" "")
                        ")"
                )
                ""
              )
              ":"
              (apply 'strcat
                     (mapcar '(lambda (f / d)
                                (setq d (strcat *agl:module "\\" m "\\" f))
                                (strcat " " f " " (itoa (if (vl-file-directory-p d) (length (dg:files d "*.lsp")) 0)))
                              )
                             '("Apps" "Remote" "Reactor")
                     )
              )
      )
    )
  )
)

;;-------------------------=={ AutoCAD }==------------------------;;

;;; The section AutoCAD of the report: the product, the system variables that change how
;;; programs load, the support file search path and the applications loaded, each check run
;;; apart (dg:try).
(defun dg:s-autocad ()
  (dg:try 'dg:acad-product)
  (dg:try 'dg:acad-vars)
  (dg:try 'dg:acad-paths)
  (dg:try 'dg:acad-loaded)
)

;;; The product of AutoCAD: its name, version, registry key and language, the AEC objects
;;; loaded, the version of Windows and the profile.
(defun dg:acad-product (/ win bld prf names)
  (dg:kv "Product" (dg:product))
  (dg:kv "Version" (strcat (vla-get-Version (dg:acad)) ", ACADVER " (dg:str (getvar "ACADVER"))))
  (dg:kv "Registry key" (dg:prodkey))
  (dg:kv "Language" (strcat (dg:str (getvar "LOCALE")) ", " (dg:str (getvar "PLATFORM"))))
  (if (vl-some '(lambda (a) (wcmatch (strcase a) "AECBASE*")) (arx))
    (dg:note "AutoCAD Architecture or MEP objects are loaded (AEC)")
  )
  (setq win "HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"
        bld (vl-registry-read win "CurrentBuild")
  )
  (dg:kv "Windows"
         (strcat (if (and bld (<= 22000 (atoi bld))) "Windows 11" (dg:str (vl-registry-read win "ProductName")))
                 " " (dg:str (vl-registry-read win "DisplayVersion")) ", build " (dg:str bld)
         )
  )
  (setq prf (vla-get-Profiles (vla-get-Preferences (dg:acad))))
  (dg:kv "Profile" (vla-get-ActiveProfile prf))
  (if (not (vl-catch-all-error-p (vl-catch-all-apply 'vla-GetAllProfileNames (list prf 'names))))
    (dg:kv "Profiles" (Agl:LM:lst->str (vlax-safearray->list names) ", "))
  )
)

;;;  System variables that change how programs load and run:
(defun dg:acad-vars (/ v)
  (dg:sub "System variables")
  (foreach n '("SECURELOAD" "LISPSYS" "ACADLSPASDOC" "DEMANDLOAD" "SDI" "CMDECHO" "NOMUTT" "FILEDIA" "CMDDIA"
               "EXPERT" "SORTENTS" "MODEMACRO" "LOGFILEMODE" "TRUSTEDDOMAINS"
              )
    (dg:item (strcat n " = " (dg:str (getvar n))))
  )
  (if (= 1 (getvar "NOMUTT")) (dg:bad "NOMUTT is 1: AutoCAD hides its prompts (a program left it on)"))
  (if (= 0 (getvar "FILEDIA")) (dg:bad "FILEDIA is 0: the file dialogs are off"))
  (if (= 0 (getvar "CMDDIA")) (dg:note "CMDDIA is 0: some dialogs open at the command line"))
  (if (= 0 (getvar "SECURELOAD")) (dg:note "SECURELOAD is 0: AutoCAD loads programs from any folder"))
  (if (= 0 (getvar "ACADLSPASDOC")) (dg:note "ACADLSPASDOC is 0: acad.lsp is loaded in the first drawing only"))
)

;;; The support file search path: each folder, a folder listed twice or missing reported.
(defun dg:acad-paths (/ lst seen)
  (dg:sub "Support file search path")
  (foreach p (dg:split (getenv "ACAD") ";")
    (cond
      ((member (strcase p) seen) (dg:bad (strcat "Listed twice in the support path: " p)))
      ((not (vl-file-directory-p p)) (dg:bad (strcat "Missing folder in the support path: " p)))
      ((dg:item p))
    )
    (setq seen (cons (strcase p) seen))
  )
  (dg:sub "Trusted locations")
  (foreach p (dg:split (getvar "TRUSTEDPATHS") ";") (dg:item p))
  (dg:sub "Startup Lisp files")
  (foreach f '("acad.lsp" "acaddoc.lsp" "acad.pgp" "acad.mnl")
    (dg:item (strcat f ": " (cond ((findfile f)) ("not found"))))
  )
)

;;; The ARX and .NET applications, the menus and the application bundles loaded.
(defun dg:acad-loaded (/ inf)
  (dg:sub "ARX and .NET applications loaded (arx)")
  (foreach a (acad_strlsort (arx)) (dg:item a))
  (dg:sub "Menus loaded")
  (vlax-for g (vla-get-MenuGroups (dg:acad))
    (dg:item (strcat (vla-get-Name g) "  " (vla-get-MenuFileName g)))
  )
  (dg:sub "Application bundles installed")
  (foreach b (dg:bundles)
    (setq inf (dg:pkg b))
    (dg:item (strcat b (if inf (strcat "  (" (dg:str (car inf)) " " (dg:str (cadr inf)) ")") "")))
  )
  (dg:sub "AutoCAD Startup Suite (APPLOAD)")
  (foreach f (cond ((dg:apploads)) ('("none"))) (dg:item f))
)

;;-------------------------=={ Conflicts }==------------------------;;

;;; The section Conflicts of the report: the Lisp files, acad.pgp aliases, reactors and
;;; display settings of other programs that clash with AggioCad, each check run apart.
(defun dg:s-conflicts ()
  (dg:try 'dg:cf-files)
  (dg:try 'dg:cf-pgp)
  (dg:try 'dg:cf-aliases)
  (dg:try 'dg:cf-reactors)
  (dg:try 'dg:cf-display)
)

;;;  The display settings of Agl-Settings (Remote\Agl-EnvColor.lsp) while Display is on:
;;;  a model space or layouts whose colors another program changed since, and the colours
;;;  of the interface and the band of the file tabs (AggioCad.Ribbon.dll), the interface
;;;  only in the dark theme of AutoCAD:
(defun dg:cf-display (/ pref st)
  (if (and Remote>>Agl:DisplayOn-p (Remote>>Agl:DisplayOn-p))
    (progn
      (setq pref (Remote>>Agl:DisplayPref))
      (foreach c '((model . "model space") (layout . "layouts"))
        (if (and (Remote>>Agl:DisplayWant (car c)) (not (Remote>>Agl:DisplayHas (car c))))
          (dg:note (strcat "Display: the " (cdr c) " colors are no longer "
                           (car (Remote>>Agl:DisplayWant (car c)))
                           " (set again when a drawing opens)"
                   )
          )
        )
      )
      ;; The interface in the colours of DynALisp, by AggioCad.Ribbon.dll (Skin.cs, an
      ;; experiment): what it does, a problem when it cannot:
      (if (car pref)
        (cond
          ((not Agl:RibbonSkin) (dg:bad (strcat "Display: Interface is " (car pref) " but AggioCad.Ribbon.dll is not loaded")))
          ((/= 0 (getvar "COLORTHEME"))
           (dg:note (strcat "Display: Interface is " (car pref) ", applied only while AutoCAD is in its dark theme (COLORTHEME 0)"))
          )
          (T
           (foreach arg '(nil "Palettes")
             (setq st (if arg (Agl:RibbonSkin arg) (Agl:RibbonSkin)))
             (if (wcmatch st "not found*,error*")
               (dg:bad (strcat "Display: the " (if arg "palettes" "ribbon") " colours cannot be set, " st " (another version of AutoCAD?)"))
               (dg:note (strcat "Display: " (if arg "palettes" "ribbon") " colours " st))
             )
           )
          )
        )
      )
      ;; The band of colour of the file tabs, by the same plugin (FileTabs.cs, an experiment):
      (if (cadddr pref)
        (cond
          ((not Agl:RibbonFileTabs)
           (dg:bad (strcat "Display: File tabs is " (cadddr pref) " but AggioCad.Ribbon.dll is not loaded"))
          )
          ((wcmatch (setq st (Agl:RibbonFileTabs)) "not found*,error*")
           (dg:bad (strcat "Display: the file tabs cannot be coloured, " st
                           " (another version of AutoCAD? (Agl:RibbonFileTabs \"Tree\") writes what it finds)"
                   )
           )
          )
          ;; the colours of the projects in a file of a newer format (a branch made after this one):
          ((wcmatch st "*newer format*")
           (dg:bad (strcat "Display: file tabs " st " (on a git clone, switch back to main or to a branch up to date with it)"))
          )
          ((dg:note (strcat "Display: file tabs " st)))
        )
      )
    )
  )
)

;;;  The Lisp files AutoCAD loads besides DynALisp: acad.lsp, acaddoc.lsp, the AutoCAD
;;;  Startup Suite, the other application bundles, and the support folders outside the
;;;  folders of AutoCAD itself (at most 300 files):
(defun dg:cf-sources (/ lst add pf)
  ;;; Add the Lisp file f to lst (of dg:cf-sources, its caller) when it exists, is not listed yet
  ;;; and is not in the folder of AggioCad; 300 files at most.
  (defun add (f)
    (if (and f
             (findfile f)
             (not (member (strcase f) (mapcar 'strcase lst)))
             (/= (strcase *agl:repo) (strcase (substr f 1 (strlen *agl:repo))))
             (< (length lst) 300)
        )
      (setq lst (cons f lst))
    )
  )
  (setq pf (strcase (cond ((getenv "ProgramFiles")) ("?"))))
  (foreach f '("acad.lsp" "acaddoc.lsp") (add (findfile f)))
  (foreach f (dg:apploads) (if (wcmatch (strcase f) "*.LSP,*.MNL") (add f)))
  (foreach b (dg:bundles)
    (if (/= (strcase b) (strcase *agl:repo))
      (foreach f (append (dg:files b "*.lsp") (dg:files b "*.mnl")) (add f))
    )
  )
  (foreach p (dg:split (getenv "ACAD") ";")
    (if (and (vl-file-directory-p p) (/= pf (strcase (substr p 1 (strlen pf)))))
      (foreach f (append (vl-directory-files p "*.lsp" 1) (vl-directory-files p "*.mnl" 1))
        (add (strcat (vl-string-right-trim "\\" p) "\\" f))
      )
    )
  )
  (reverse lst)
)

;;;  Name of the command defined at position p of the line s (after "(DEFUN C:"):
(defun dg:cf-name (s p / e)
  (setq s (substr s (+ p 10))
        e 0
  )
  (while (and (< e (strlen s)) (not (member (substr s (1+ e) 1) '(" " "(" "\t" ")")))) (setq e (1+ e)))
  (substr s 1 e)
)

;;; The Lisp files of other programs (dg:cf-sources): each one that replaces S::STARTUP or
;;; defines a command or a function of AggioCad is reported as a conflict.
(defun dg:cf-files (/ names srcs u p n rea)
  (dg:sub "Lisp files of other programs")
  (setq names (dg:dylnames)
        srcs  (dg:cf-sources)
  )
  (dg:kv "Files read" (itoa (length srcs)))
  (foreach f srcs
    (setq rea nil)
    (foreach s (dg:lines f 20000)
      (setq u (strcase s))
      (if (not (wcmatch (vl-string-left-trim " \t" u) ";*"))
        (progn
          (if (vl-string-search "(DEFUN S::STARTUP" u)
            (dg:bad (strcat f " defines S::STARTUP with DEFUN: the AggioCad startup, added to S::STARTUP, may not run"))
          )
          (if (and (setq p (vl-string-search "(DEFUN C:" u)) (member (setq n (dg:cf-name u p)) names))
            (dg:bad (strcat f " defines the command " n ", also an AggioCad command or alias"))
          )
          (if (vl-string-search "UNDEFINE" u) (dg:note (strcat f " undefines AutoCAD commands")))
          (if (vl-string-search "(VLR-" u) (setq rea t))
        )
      )
    )
    (if rea (dg:note (strcat f " makes reactors")))
  )
)

;;;  The aliases of acad.pgp named as a DynALisp command or alias defined in this
;;;  drawing (a command turned off, an alias not defined, takes nothing):
(defun dg:cf-pgp (/ pgp als rows ons r)
  (setq pgp  (Agl:PgpAliases)
        als  (Agl:AliasRead)
        rows (vl-catch-all-apply 'Agl:Suite '(nil))
  )
  (dg:kv "acad.pgp" (cond ((findfile "acad.pgp")) ("not found")))
  (if (listp rows)
    (foreach r rows
      (if (and (= "1" (car r)) (/= "" (nth 1 r))) (setq ons (cons (list (dg:cmd (nth 1 r)) (nth 3 r)) ons)))
    )
  )
  (foreach p pgp
    (cond
      ((setq r (assoc (car p) ons))
       (dg:bad (strcat "acad.pgp alias " (car p) " (" (cdr p) ") has the name of the AggioCad command "
                       (car p) " (Modules\\" (cadr r) "): rename the command or turn it off in Agl-Suite"
               )
       )
      )
      ((member (car p) (mapcar 'strcase *agl:dyndefs*))
       (dg:bad (strcat "acad.pgp alias " (car p) " (" (cdr p) ") has the name of an AggioCad custom preset command"))
      )
      ((and (member (car p) (mapcar 'strcase *agl:aliasdefs*)) (setq r (assoc (car p) als)))
       (dg:bad (strcat "acad.pgp alias " (car p) " (" (cdr p) ") has the name of the AggioCad alias of "
                       (cdr r) ": give " (cdr r) " another alias in Agl-Suite"
               )
       )
      )
    )
  )
)

;;;  The DynALisp aliases not defined, their name being taken:
(defun dg:cf-aliases (/ n)
  (setq n 0)
  (foreach p (Agl:AliasRead)
    (if (and (eval (read (strcat "C:" (cdr p)))) (not (member (car p) (mapcar 'strcase *agl:aliasdefs*))))
      (progn
        (setq n (1+ n))
        (dg:bad (strcat "Alias " (car p) " of " (cdr p) " not defined: " (car p) " is already "
                        (cond ((Agl:AliasTaken (car p))) ("a command"))
                )
        )
      )
    )
  )
  (if (= 0 n) (dg:kv "Aliases" "every alias of a command turned on is defined"))
)

;;;  The reactors of other programs in this drawing:
(defun dg:cf-reactors (/ n)
  (setq n 0)
  (foreach grp (vlr-reactors)
    (foreach r (cdr grp)
      (if (not (wcmatch (dg:str (vlr-data r)) "Dyl-*"))
        (progn
          (setq n (1+ n))
          (dg:note (strcat "Reactor of another program: " (dg:str (car grp)) " " (dg:str (vlr-data r))
                           (if (vlr-pers-p r) " [saved in the drawing]" "")
                           (if (eq (car grp) :VLR-Object-Reactor) (strcat ", " (itoa (length (vlr-owners r))) " object(s)") "")
                           " -> " (dg:str (vlr-reactions r))
                   )
          )
        )
      )
    )
  )
  (dg:kv "Reactors of other programs" (itoa n))
)

;;-------------------------=={ Startup Suite }==------------------------;;

;;; The section Startup Suite of the report: its rows and its aliases, each check run apart.
(defun dg:s-suite ()
  (dg:try 'dg:suite-rows)
  (dg:try 'dg:suite-aliases)
)

;;; The rows of the Startup Suite: its file (a newer default reported), the commands it turns
;;; on and their modules, and what it points to that is missing.
(defun dg:suite-rows (/ recs on mods m paths undef seen docs)
  (setq recs (Agl:SuiteRecs))
  (dg:kv "File" (Agl:UserFile *agl:suite))
  (if (and (/= *agl:suite (Agl:UserFile *agl:suite))
           (Agl:SuiteNewer-p (Agl:SuiteTime *agl:suite) (Agl:SuiteTime (Agl:UserFile *agl:suite)))
      )
    (dg:note "The default StartupSuite.csv is newer than your copy (an update)")
  )
  (if (not recs) (dg:bad "StartupSuite.csv cannot be read"))
  (setq on (vl-remove-if-not '(lambda (r) (= "1" (car r))) recs))
  (dg:kv "Rows / turned on" (strcat (itoa (length recs)) " / " (itoa (length on))))
  (foreach r recs
    (setq m (nth 3 r))
    (setq mods (if (assoc m mods)
                 (subst (list m (1+ (cadr (assoc m mods))) (+ (caddr (assoc m mods)) (if (= "1" (car r)) 1 0)))
                        (assoc m mods)
                        mods
                 )
                 (cons (list m 1 (if (= "1" (car r)) 1 0)) mods)
               )
    )
    (if (not (member (strcase (nth 5 r)) paths)) (setq paths (cons (strcase (nth 5 r)) paths)))
  )
  (foreach m (reverse mods) (dg:item (strcat (car m) ": " (itoa (caddr m)) " on of " (itoa (cadr m)))))
  (foreach p paths
    (if (not (findfile (Agl:ModPath p))) (dg:bad (strcat "File of the Startup Suite missing: " p)))
  )
  ;;  Turned on, so defined at startup (the command or its autoload stub):
  (foreach r on
    (if (and (/= "" (nth 1 r)) (not (eval (read (strcat "C:" (dg:cmd (nth 1 r)))))))
      (setq undef (cons (dg:cmd (nth 1 r)) undef))
    )
  )
  (if undef
    (dg:bad (strcat (itoa (length undef)) " command(s) turned on but not defined: "
                    (Agl:LM:lst->str (reverse undef) ", ")
            )
    )
  )
  (foreach r recs
    (if (/= "" (nth 1 r))
      (if (member (dg:cmd (nth 1 r)) seen)
        (dg:bad (strcat "Command in two files: " (dg:cmd (nth 1 r))))
        (setq seen (cons (dg:cmd (nth 1 r)) seen))
      )
    )
  )
  ;;  The docs page of each main command (Agl-*, Dyl-*, LM-*), on the website or on this
  ;;  computer (Agl:DocsFind):
  (foreach r recs
    (if (and (wcmatch (dg:cmd (nth 1 r)) "AGL-*,DYL-*,LM-*")
             (wcmatch (strcase (nth 5 r)) "*\\APPS\\*")
             (not (Agl:DocsFind (strcat (vl-filename-directory (Agl:ModPath (dg:repl (nth 5 r) "\\Apps\\" "\\Docs\\")))
                                    "\\" (vl-filename-base (nth 5 r)) ".htm"
                            )
                  )
             )
        )
      (setq docs (cons (vl-filename-base (nth 5 r)) docs))
    )
  )
  (if docs (dg:note (strcat "Main command(s) without a docs page: " (Agl:LM:lst->str (reverse docs) ", "))))
)

;;;  An alias of a command neither in the Startup Suite nor a dynamic child (a
;;;  custom preset, Agl:DynList) is left over from a command removed or renamed:
(defun dg:suite-aliases (/ als cmds)
  (setq als  (Agl:AliasRead)
        cmds (append (mapcar '(lambda (r) (dg:cmd (nth 1 r))) (Agl:SuiteRecs))
                     (mapcar '(lambda (d) (strcase (car d))) (Agl:DynList))
             )
  )
  (dg:kv "Aliases.csv" (Agl:UserFile *agl:alias))
  (dg:kv "Aliases / defined" (strcat (itoa (length als)) " / " (itoa (length *agl:aliasdefs*))))
  (foreach p als
    (if (not (member (cdr p) cmds)) (dg:bad (strcat "Alias " (car p) " of a command not in the Startup Suite: " (cdr p))))
  )
)

;;-------------------------=={ Settings }==------------------------;;

;;; The section Settings of the report: the AggioCad settings, the user copies, the data
;;; files, the assemblies and the materials, each check run apart.
(defun dg:s-settings ()
  (dg:try 'dg:set-values)
  (dg:try 'dg:set-user)
  (dg:try 'dg:set-csv)
  (dg:try 'dg:set-asm)
  (dg:try 'dg:set-mat)
)

;;;  Every Dynalisp* user setting, local ones included: (name ...):
(defun dg:setnames ()
  (acad_strlsort
    (vl-remove-if-not
      '(lambda (n) (and (= 'STR (type n)) (wcmatch (strcase n) "DYNALISP?*")))
      (vl-registry-descendents (strcat "HKEY_CURRENT_USER\\" (dg:prodkey) "\\FixedProfile\\General") T)
    )
  )
)

;;; The AggioCad settings (each setenv value), and whether the Settings window of .NET is
;;; loaded and has changes no drawing applied yet.
(defun dg:set-values ()
  (dg:sub "AggioCad settings")
  (foreach n (dg:setnames) (dg:item (strcat n " = " (dg:str (getenv n)))))
  ;; The Settings window of .NET (AggioCad.Windows.dll), and what it saved that no drawing
  ;; applied (Agl:SetPending: the startup step of each drawing does):
  (if (not Agl:SettingsWindow)
    (dg:bad "Settings window not available: AggioCad.Windows.dll is not loaded (Agl-Settings cannot open).")
  )
  (if (and Agl:SetPending-p (Agl:SetPending-p))
    (dg:bad (strcat "Settings saved but not applied in a drawing yet: " (getenv "DynalispSettingsPending")
                    ". Open a drawing again, or run Agl-Settings and Save."
            )
    )
  )
)

;;;  The user copies, and whether an update brought a newer default:
(defun dg:set-user (/ def)
  (dg:sub "Your files (User folder)")
  (if (vl-file-directory-p *agl:user)
    (foreach f (dg:files *agl:user "*")
      (setq def (strcat *agl:contents (substr f (1+ (strlen *agl:user)))))
      (dg:item (strcat (dg:rel f *agl:user) "  " (dg:str (dg:date f)) "  " (itoa (cond ((vl-file-size f)) (0))) " bytes"
                       (cond
                         ((wcmatch (strcase f) (strcat "*" (strcase *agl:userdirmark*))) "")
                         ((not (findfile def)) "  (no default)")
                         ((Agl:SuiteNewer-p (Agl:SuiteTime def) (Agl:SuiteTime f)) "  (the default is newer)")
                         ("")
                       )
               )
      )
    )
    (dg:item "none")
  )
)

;;;  Number of fields of a CSV line, the separators inside quotes skipped:
(defun dg:fields (str sep / n q c)
  (setq n 1
        q nil
        sep (ascii sep)
  )
  (foreach c (vl-string->list str)
    (cond
      ((= c 34) (setq q (not q)))
      ((and (= c sep) (not q)) (setq n (1+ n)))
    )
  )
  n
)

;;;  Every data file of DynALisp (Resources and the Res folders of the modules, MyTools
;;;  left out) as DynALisp reads it (its user copy when there is one): its rows, and the
;;;  time to read them all:
(defun dg:set-csv (/ files t0 tot f lines hdr sep nf odd)
  (dg:sub "Data files (CSV)")
  (setq files (dg:files *agl:resources "*.csv"))
  (foreach m (vl-remove-if '(lambda (x) (or (wcmatch x "*.*") (= (strcase x) (strcase (vl-filename-base *agl:custom)))))
                           (vl-directory-files *agl:module nil -1)
             )
    (if (vl-file-directory-p (strcat *agl:module "\\" m "\\Res"))
      (setq files (append files (dg:files (strcat *agl:module "\\" m "\\Res") "*.csv")))
    )
  )
  (setq tot 0)
  (foreach d files
    (setq f     (Agl:UserFile d)
          t0    (getvar "MILLISECS")
          lines (vl-remove-if '(lambda (l) (= "" (vl-string-trim " \t" l))) (dg:lines f nil))
          tot   (+ tot (- (getvar "MILLISECS") t0))
          hdr   (car lines)
          odd   0
    )
    (cond
      ((not lines) (dg:bad (strcat "Cannot be read or empty: " (dg:rel f *agl:repo))))
      (T
       (setq sep (cond ((vl-string-search ";" hdr) ";") ((vl-string-search "\t" hdr) "\t") (","))
             nf  (dg:fields hdr sep)
       )
       (foreach l (cdr lines) (if (/= nf (dg:fields l sep)) (setq odd (1+ odd))))
       (if (< 0 odd)
         (dg:note (strcat (dg:rel f *agl:repo) ": " (itoa odd) " of " (itoa (1- (length lines)))
                          " row(s) do not have the " (itoa nf) " fields of the header"
                  )
         )
       )
      )
    )
  )
  (dg:kv "Files" (strcat (itoa (length files)) " read in " (itoa tot) " ms"))
)

;;;  The assembly presets of Quick Draw (QuickDrawAssemblies.csv): how many, with the default
;;;  assemblies (as-*, the typical assemblies of the building code, read from the file as
;;;  shipped when a user copy does not have them yet), and the Quick
;;;  Draw presets whose assembly (column 38: its id) is not one of them (drawn without
;;;  layers). A column with ":" is the layers of a preset of an older file, made an assembly
;;;  preset when the Quick Draw window opens:
(defun dg:set-asm (/ ids defs bad v)
  (if (and Remote>>Agl:PresetCsv (Remote>>Agl:PresetProp "QuickDrawAssembly" 'header))
    (progn
      (dg:sub "Assembly presets")
      (setq ids  (mapcar '(lambda (a) (strcase (car a))) (Remote>>Agl:PresetCsv "QuickDrawAssembly"))
            defs (vl-remove-if-not '(lambda (id) (wcmatch id "AS-?*"))
                                   (mapcar '(lambda (a) (strcase (car a)))
                                           (Agl:CsvRead (Remote>>Agl:PresetDefault "QuickDrawAssembly") 1)
                                   )
                 )
      )
      (foreach id defs (if (not (member id ids)) (setq ids (cons id ids))))
      (dg:kv "Default assemblies" (itoa (length defs)))
      (foreach r (Remote>>Agl:PresetCsv "QuickDraw")
        (setq v (vl-string-trim " " (cond ((nth 38 r)) (""))))
        (if (and (/= "" v) (not (vl-string-search ":" v)) (not (member (strcase v) ids)))
          (setq bad (cons (nth 2 r) bad))
        )
      )
      (dg:kv "Assemblies" (itoa (length ids)))
      (if bad
        (dg:bad (strcat "Quick Draw presets whose assembly no longer exists: " (Agl:LM:lst->str (reverse bad) ", ")))
      )
    )
  )
)

;;;  The materials and their hatch presets: a materials file of DynALisp 1.1 and older not split
;;;  yet (each material its own hatch), a material whose hatch preset no longer exists (drawn
;;;  without hatch), the materials in a group that is not one of the groups of the materials
;;;  (MaterialGroups.csv: still listed, after the others), a User copy of the HatchPresets.csv
;;;  of DynALisp 1.0 (not read):
(defun dg:set-mat (/ b ids bad f grps odd)
  (if Remote>>Agl:MaterialBoth
    (progn
      (dg:sub "Materials")
      ;;  (never split here: the report changes no file)
      (if (Remote>>Agl:MaterialOld-p)
        (dg:note "The materials file is of DynALisp 1.1 or older: it is split into materials and hatch presets when it is read")
        (progn
          (setq b   (Remote>>Agl:MaterialBoth)
                ids (mapcar 'car (car b))
          )
          (dg:kv "Materials" (itoa (length (cadr b))))
          (dg:kv "Hatch presets" (itoa (length ids)))
          (foreach m (cadr b)
            (foreach i '(3 4)
              (if (and (/= "" (nth i m)) (not (member (nth i m) ids)))
                (setq bad (cons (strcat (nth 2 m) " (" (nth i m) ")") bad))
              )
            )
          )
          (if bad
            (dg:bad (strcat "Materials whose hatch preset no longer exists: " (Agl:LM:lst->str (reverse bad) ", ")))
          )
          (if Remote>>Agl:GroupsOf
            (progn
              (setq grps (mapcar 'strcase (Remote>>Agl:GroupsOf "Material")))
              (dg:kv "Groups of the materials" (itoa (length grps)))
              (foreach m (cadr b)
                (if (not (member (strcase (nth 1 m)) grps)) (setq odd (cons (strcat (nth 2 m) " (" (nth 1 m) ")") odd)))
              )
              (if odd
                (dg:note (strcat "Materials in a group that is not one of the groups of the materials: " (Agl:LM:lst->str (reverse odd) ", ")))
              )
            )
          )
        )
      )
      (setq f (Agl:UserFile (Remote>>Agl:PresetDefault "HatchPreset")))
      (if (and (/= (strcase f) (strcase (Remote>>Agl:PresetDefault "HatchPreset")))
               (/= (Remote>>Agl:PresetFile "HatchPreset") f)
          )
        (dg:note "The User copy of HatchPresets.csv is the file of DynALisp 1.0: not read (saving the hatch presets replaces it)")
      )
    )
  )
)

;;-------------------------=={ Reactors }==------------------------;;

;;; The section Reactors of the report: the state of the reactors of AggioCad and those of
;;; this drawing, each check run apart.
(defun dg:s-reactors ()
  (dg:try 'dg:rea-state)
  (dg:try 'dg:rea-list)
)

;;; The state of the reactors: the settings that turn them on, the counter fix, and what the
;;; reactors of AggioCad.Windows.dll did (Agl:Reactors), with the error they kept.
(defun dg:rea-state (/ on net)
  (setq on (= "1" (getenv "DynalispReactors")))
  (foreach v '("DynalispReactors" "DynalispPhaseAuto" "DynalispObjectKeys" "DynalispDrawOrderAuto" "DynalispSettingsSync")
    (dg:kv v (getenv v))
  )
  (dg:kv "Counter fix (Agl:CmdTop-p)" (if Agl:CmdTop-p "loaded" "not loaded"))
  ;;  Auto layer keys, Auto-phase, Auto draw order and Settings sync are done by the
  ;;  reactors of AggioCad.Windows.dll (Reactors.cs): what they did, the error they kept:
  (if Agl:Reactors
    (progn
      (setq net (Agl:Reactors))
      (foreach p net (dg:kv (strcat "C# " (car p)) (cadr p)))
      (if (cadr (assoc "error" net)) (dg:bad (strcat "The reactors of AggioCad.Windows.dll stopped on an error: " (cadr (assoc "error" net)))))
      (if (and (= "" (getvar "CMDNAMES")) (< 0 (cadr (assoc "depth" net))))
        (dg:bad "The C# reactors count a command running while none is: their count is stuck")
      )
    )
    (if (and on (vl-some '(lambda (v) (= "1" (getenv v))) '("DynalispPhaseAuto" "DynalispObjectKeys" "DynalispDrawOrderAuto" "DynalispSettingsSync")))
      (dg:bad "Auto-phase, Auto layer keys, Auto draw order or Settings sync is on, but AggioCad.Windows.dll, which does them, is not loaded")
    )
  )
  (dg:kv "MODEMACRO" (getvar "MODEMACRO"))
)

;;; The reactors of this drawing, by kind: their data, owners and reactions.
(defun dg:rea-list ()
  (dg:sub "Reactors of this drawing")
  (foreach grp (vlr-reactors)
    (dg:item (strcat (dg:str (car grp)) ": " (itoa (length (cdr grp)))))
    (foreach r (cdr grp)
      (dg:item (strcat "  " (dg:str (vlr-data r)) (if (vlr-added-p r) "" " [disabled]")
                       (if (vlr-pers-p r) " [saved in the drawing]" "")
                       (if (eq (car grp) :VLR-Object-Reactor) (strcat " owners: " (itoa (length (vlr-owners r)))) "")
                       " -> " (dg:str (mapcar 'car (vlr-reactions r)))
               )
      )
    )
  )
)

;;-------------------------=={ Drawing }==------------------------;;

;;; The section Drawing of the report: the file, the spaces, the tables, the objects, the
;;; revisions and the materials of this drawing, each check run apart.
(defun dg:s-drawing ()
  (dg:try 'dg:dwg-file)
  (dg:try 'dg:dwg-spaces)
  (dg:try 'dg:dwg-tables)
  (dg:try 'dg:dwg-objects)
  (dg:try 'dg:dwg-revisions)
  (dg:try 'dg:dwg-materials)
  (dg:try 'dg:dwg-simulation)
  (dg:try 'dg:dwg-regen)
)

;;;  The objects that carry a material (their DynALisp data, see Remote>>Agl:MaterialTags):
;;;  how many, of how many materials, those of a material that no longer exists (a problem: a
;;;  simulation cannot read them) and how many are closed outlines rather than hatches.
;;;  Counts only: the id of a material of one's own can name a client:
(defun dg:dwg-materials (/ ss i e id ids gone n reg own)
  (dg:sub "Material of the objects (Pst-MaterialAssign)")
  (cond
    ((not Remote>>Agl:MaterialTags) (dg:bad "Remote\\Agl-Materials.lsp is not loaded"))
    ((not (setq ss (ssget "_X" (list (list -3 (list *mt:apps*))))))
     (dg:item "No object carries a material")
    )
    (T
     (setq i 0 n 0 reg 0)
     (repeat (sslength ss)
       (setq e (ssname ss i)
             i (1+ i)
       )
       (if (setq id (Remote>>Agl:MaterialOf e))
         (progn
           (setq n (1+ n))
           (if (not (member id ids)) (setq ids (cons id ids)))
           (if (/= "HATCH" (cdr (assoc 0 (entget e)))) (setq reg (1+ reg)))
         )
       )
     )
     (foreach x ids
       (if (not (or (assoc x (cadr (Remote>>Agl:MaterialBoth))) (assoc x (Remote>>Agl:MaterialRowDefs))))
         (setq gone (cons x gone))
       )
     )
     (setq own (vl-remove-if '(lambda (x) (assoc x (Remote>>Agl:MaterialRowDefs))) ids))
     (dg:kv "Objects with a material" (strcat (itoa n) " (" (itoa reg) " closed outline(s), the others hatches)"))
     (dg:kv "Materials used" (strcat (itoa (length ids)) " (" (itoa (length own)) " of one's own)"))
     (if gone
       (dg:bad (strcat (itoa (length gone)) " material(s) used in the drawing no longer exist: give their objects another one (Pst-MaterialAssign)"))
     )
    )
  )
)

;;;  The simulation zones and the climate zones of the drawing (Agl-Simulation, their DynALisp
;;;  data: Role SimulationZone or Climate), and the climates of Climates.csv: a climate zone
;;;  of a climate the file no longer has is a problem. Counts only:
(defun dg:dwg-simulation (/ ss i e role f rows clims zones czs gone notemp n full part)
  (dg:sub "Simulation zones (Agl-Simulation)")
  (setq f     (Agl:UserFile (strcat *agl:res "\\Climates.csv"))
        rows  (if (findfile f) (vl-remove-if '(lambda (r) (= "" (car r))) (Agl:CsvRead f 30)))
        clims (mapcar '(lambda (r) (strcase (car r))) rows)
        notemp (vl-remove-if '(lambda (r) (distof (vl-string-translate "," "." (cond ((nth 2 r)) (""))) 2)) rows)
        zones 0
        czs   0
        gone  0
  )
  (dg:kv "Climates" (if clims (itoa (length clims)) "none (the defaults: Interior and Exterior)"))
  ;;  Play refuses a zone with a climate without a temperature:
  (if notemp
    (dg:note (strcat "Climates without a temperature (Play refuses them until one is typed): "
                     (Agl:LM:lst->str (mapcar 'cadr notemp) ", ")
             )
    )
  )
  ;;  The months of the monthly balance (columns 6 to 29): all 24 or none, else it refuses them:
  (foreach r rows
    (setq n (length (vl-remove "" (mapcar '(lambda (c) (cond ((nth c r)) (""))) '(6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 28 29)))))
    (cond ((= 24 n) (setq full (cons (cadr r) full))) ((< 0 n) (setq part (cons (cadr r) part))))
  )
  (dg:kv "Climates with their months" (if full (Agl:LM:lst->str (reverse full) ", ") "none"))
  (if part
    (dg:note (strcat "Climates with some months and not all (the monthly balance refuses them): "
                     (Agl:LM:lst->str (reverse part) ", ")
             )
    )
  )
  (if (not clims) (setq clims '("CL-INTERIOR" "CL-EXTERIOR")))
  (if (and Remote>>Agl:MaterialTag (setq ss (ssget "_X" (list (list -3 (list *mt:apps*))))))
    (progn
      (setq i 0)
      (repeat (sslength ss)
        (setq e    (ssname ss i)
              i    (1+ i)
              role (strcase (cond ((Remote>>Agl:MaterialTag e "Role")) ("")))
        )
        (cond
          ((= role "SIMULATIONZONE") (setq zones (1+ zones)))
          ((= role "CLIMATE")
           (setq czs (1+ czs))
           (if (not (member (strcase (cond ((Remote>>Agl:MaterialTag e "Climate")) (""))) clims)) (setq gone (1+ gone)))
          )
        )
      )
    )
  )
  (dg:kv "Simulation zones" (itoa zones))
  (dg:kv "Climate zones" (itoa czs))
  (if (< 0 gone)
    (dg:bad (strcat (itoa gone) " climate zone(s) of a climate that Climates.csv no longer has: place them again (Pst-SimulationClimate)"))
  )
)

;;;  The revisions of the project of the drawing (Agl-Revisions): its files, and the title
;;;  blocks of the layouts that have revisions. No project name or folder (they can name a
;;;  client):
(defun dg:dwg-revisions (/ prj revs maps shts scan xr n)
  (dg:sub "Revisions (Agl-Revisions)")
  (dg:kv "DynalispRevisionSync" (getenv "DynalispRevisionSync"))
  (cond
    ((not Remote>>Agl:RevProjectOf) (dg:bad "Remote\\Agl-Revisions.lsp is not loaded"))
    ((not (setq prj (Remote>>Agl:RevProjectOf))) (dg:item "Not in a Project Navigator project (no .apj from its folder up)"))
    (T
     (setq revs (Remote>>Agl:RevRead prj)
           maps (Remote>>Agl:RevBlocks)
           shts (Remote>>Agl:RevSheets prj)
     )
     (dg:kv "Project" "found (.apj)")
     (dg:kv "Sheet folder" (if (vl-file-directory-p (nth 4 prj)) "found" "missing"))
     (dg:kv "Revisions" (strcat (itoa (length revs)) " (" (itoa (length (vl-remove-if-not '(lambda (r) (= "1" (nth 6 r))) revs))) " issued)"))
     (dg:kv "Settings" (Agl:LM:lst->str (mapcar '(lambda (s) (strcat (car s) "=" (cdr s))) (Remote>>Agl:RevSettings prj)) ", "))
     (dg:kv "Sheets.csv" (strcat (itoa (length shts)) " sheet(s)"))
     (dg:kv "Title blocks set up" (itoa (length maps)))
     ;;  (n nil for each file: a file missing must not close the one before again)
     (foreach f '("Revisions.csv" "Sheets.csv")
       (setq n nil)
       (if (and (findfile (Remote>>Agl:RevPath prj f)) (not (setq n (open (Remote>>Agl:RevPath prj f) "r"))))
         (dg:bad (strcat f " of the project cannot be read"))
         (if n (close n))
       )
     )
     (dg:kv "This drawing" (if (Remote>>Agl:RevSheetThis prj) "a sheet of the project" "not in the sheet folder"))
     (vlax-for lay (vla-get-Layouts (dg:doc))
       (if (= :vlax-false (vla-get-ModelType lay))
         (progn
           (setq scan (Remote>>Agl:RevScan (vla-get-Block lay) maps)
                 xr   (Remote>>Agl:RevXrecGet lay)
           )
           (dg:item (strcat (vla-get-Name lay) ": " (itoa (length (car xr))) " revision(s) given, "
                            (itoa (length (car scan))) " in clouds, " (itoa (length (caddr scan))) " title block(s)"
                            (if (and xr (= 1 (cadr xr))) ", attributes to set again (ObjectDBX)" "")
                    )
           )
           (if (and (or (car xr) (car scan)) (not (caddr scan)))
             (dg:bad (strcat "Layout " (vla-get-Name lay) " has revisions but no title block set up (REVTB)"))
           )
         )
       )
     )
    )
  )
)

;;; The drawing: its file, size and date, whether it changed since saved, and its system
;;; variables of units and scale.
(defun dg:dwg-file (/ f)
  (setq f (strcat (getvar "DWGPREFIX") (getvar "DWGNAME")))
  (dg:kv "Drawing" (if (= 1 (getvar "DWGTITLED")) f (strcat (getvar "DWGNAME") " (never saved)")))
  (if (and (= 1 (getvar "DWGTITLED")) (vl-file-size f))
    (dg:kv "File" (strcat (itoa (/ (vl-file-size f) 1024)) " KB, saved " (dg:str (dg:date f))))
  )
  (dg:kv "Changed since saved" (if (= 0 (getvar "DBMOD")) "no" "yes"))
  (foreach n '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE" "DIMSCALE" "LTSCALE" "PSLTSCALE" "MSLTSCALE"
               "CTAB" "TILEMODE"
              )
    (dg:item (strcat n " = " (dg:str (getvar n))))
  )
  (dg:kv "Active phase" (if Remote>>Agl:PhaseGet (Remote>>Agl:PhaseGet)))
  (dg:kv "Draw order preset" (if Remote>>Agl:DrawOrderPreset (Remote>>Agl:DrawOrderPreset)))
)

;;;  Objects and draw order entries of model space and each layout:
(defun dg:dwg-spaces (/ blk cnt srt)
  (dg:sub "Spaces: objects / draw order entries")
  (vlax-for lay (vla-get-Layouts (dg:doc))
    (setq blk (vla-get-Block lay)
          cnt (vla-get-Count blk)
          srt (dg:sortn blk)
    )
    (dg:item (strcat (vla-get-Name lay) ": " (itoa cnt) " / " (if srt (itoa srt) "no table")))
    (if (and srt (< cnt srt)) (dg:bad (strcat (vla-get-Name lay) " has more draw order entries than objects (Do-Rebuild cleans them)")))
  )
)

;;; The tables of the drawing: the layers (off, frozen, locked), the block definitions and
;;; the xrefs.
(defun dg:dwg-tables (/ n off frz lck blks xrs ed)
  (setq n 0 off 0 frz 0 lck 0)
  (vlax-for l (vla-get-Layers (dg:doc))
    (setq n (1+ n))
    (if (= :vlax-false (vla-get-LayerOn l)) (setq off (1+ off)))
    (if (= :vlax-true (vla-get-Freeze l)) (setq frz (1+ frz)))
    (if (= :vlax-true (vla-get-Lock l)) (setq lck (1+ lck)))
  )
  (dg:kv "Layers" (strcat (itoa n) " (" (itoa off) " off, " (itoa frz) " frozen, " (itoa lck) " locked)"))
  (setq blks 0)
  (vlax-for b (vla-get-Blocks (dg:doc))
    (cond
      ((= :vlax-true (vla-get-IsLayout b)))
      ((= :vlax-true (vla-get-IsXRef b)) (setq xrs (cons b xrs)))
      ((setq blks (1+ blks)))
    )
  )
  (dg:kv "Block definitions" (itoa blks))
  (dg:kv "Xrefs" (itoa (length xrs)))
  (foreach x (reverse xrs)
    (setq ed (tblsearch "BLOCK" (vla-get-Name x)))
    (dg:item (strcat (vla-get-Name x) "  " (dg:str (cdr (assoc 1 ed)))))
    (if (and ed (/= 32 (logand 32 (cdr (assoc 70 ed)))))
      (dg:bad (strcat "Xref not loaded or not found: " (vla-get-Name x)))
    )
  )
)

;;;  The kinds of objects of the drawing (at most 100 000 counted):
(defun dg:dwg-objects (/ ss i typ lst)
  (if (setq ss (ssget "_X"))
    (progn
      (dg:kv "Objects" (itoa (sslength ss)))
      (if (< (sslength ss) 100000)
        (progn
          (setq i 0)
          (repeat (sslength ss)
            (setq typ (cdr (assoc 0 (entget (ssname ss i))))
                  lst (if (assoc typ lst) (subst (cons typ (1+ (cdr (assoc typ lst)))) (assoc typ lst) lst) (cons (cons typ 1) lst))
                  i   (1+ i)
            )
          )
          (setq lst (vl-sort lst '(lambda (a b) (> (cdr a) (cdr b)))))
          (dg:sub "Kinds of objects")
          (foreach p lst (dg:item (strcat (itoa (cdr p)) "  " (car p))))
          (if (assoc "ACAD_PROXY_ENTITY" lst)
            (dg:note "The drawing has proxy objects (made by an application not loaded)")
          )
        )
      )
    )
    (dg:kv "Objects" "0")
  )
)

;;;  The time to regenerate every viewport, 3 times (through ActiveX: no command runs):
(defun dg:dwg-regen (/ t0 lst)
  (repeat 3
    (setq t0 (getvar "MILLISECS"))
    (vla-Regen (dg:doc) acAllViewports)
    (setq lst (cons (- (getvar "MILLISECS") t0) lst))
  )
  (dg:kv "Regen" (strcat (itoa (/ (apply '+ lst) 3)) " ms on average " (dg:str (reverse lst))))
)

;;-------------------------=={ Interface }==------------------------;;

;;;  The colours of the interface and the bands of the file tabs (Display of Agl-Settings,
;;;  AggioCad.Ribbon.dll, an experiment): the settings, what the plugin does with each part,
;;;  the native palettes and the web pages it found, what it did when since it loaded (the
;;;  Timeline: a part late at startup), what still shows a blue-grey of AutoCAD (the Hosted
;;;  report: each WPF element and native window, and where its colour comes from) and the
;;;  colour themes of AutoCAD in C++ (read only, and only where the plugin found them: AutoCAD
;;;  2027). The diagnostics of (Agl:RibbonSkin ...), gathered: the plugin writes its long reports
;;;  to %TEMP%, read back here. (Agl:RibbonSkin "Hosted" "Push"), which changes the themes, is
;;;  never run. Then the Start page of DynALisp (Overrides of Agl-Settings, AggioCad.Windows.dll,
;;;  an experiment too): what it found of the Start tab, and while it is on the windows around
;;;  the browsers of AutoCAD ((Agl:StartPage "Tree"), for another version of AutoCAD).
(defun dg:s-interface (/ pal prt)
  (dg:sub "Settings")
  (foreach k '("DynalispDisplayOn" "DynalispInterface" "DynalispBackground" "DynalispLayoutBackground" "DynalispFileTabColors" "DynalispScaledLineweights" "DynalispDisplayColors" "DynalispDisplayColorsNoPlot" "DynalispDisplayColorsNoPlotColor" "DynalispDisplayColorsLayer0" "DynalispDisplayColorsLayer0Color" "DynalispScaledLineweightsLayer0" "DynalispScaledLineweightsNoPlot" "DynalispDisplayWheelKey" "DynalispDisplayWheelSegments" "DynalispStartPage" "DynalispActivity" "DynalispStartPinnedColumns" "DynalispStartRecentColumns" "DynalispStartActivityMeasure")
    (dg:kv k (getenv k))
  )
  (dg:kv "COLORTHEME" (getvar "COLORTHEME"))
  (dg:kv "STARTMODE" (getvar "STARTMODE"))
  (dg:startpage)
  (dg:agl-lineweights)
  (dg:agl-displaycolors)
  ;; The Display wheel (Wheel.cs of AggioCad.Windows.dll): its shortcut caught or not:
  (cond
    ((not Agl:DisplayWheel) (dg:note "Display wheel: AggioCad.Windows.dll is not loaded"))
    ((wcmatch (setq prt (Agl:DisplayWheel "Status")) "*not understood*,*NOT caught*") (dg:bad (strcat "Display wheel: " prt)))
    ((dg:kv "Display wheel" prt))
  )
  (if (not Agl:RibbonSkin)
    (dg:note "AggioCad.Ribbon.dll is not loaded: the interface keeps the colors of AutoCAD")
    (progn
      (dg:sub "What the plugin does")
      (dg:kv "Ribbon" (Agl:RibbonSkin))
      (dg:kv "Palettes" (setq pal (Agl:RibbonSkin "Palettes")))
      (if Agl:RibbonFileTabs (dg:kv "File tabs" (Agl:RibbonFileTabs)))
      ;; Parts of the plugin turned off for a test of a slowness (Pst-DiagnosticsReactorEvents):
      (if (and Agl:RibbonWork (/= (setq prt (Agl:RibbonWork "Parts")) "none off"))
        (dg:note (strcat "Parts of AggioCad.Ribbon.dll turned off for a test: " prt " (DynalispRibbonOff; (Agl:RibbonWork \"On\" \"all\") turns them on)"))
      )
      ;; The guard of the WPF queue (Guard.cs): the stops of the ribbon and the palettes it saw:
      (if Agl:RibbonWork (dg:kv "WPF queue" (Agl:RibbonWork "Guard")))
      ;; A recording running (Pst-DiagnosticsRecord):
      (if (and Agl:RibbonRecord (Agl:RibbonRecord))
        (dg:note "A recording is running (Pst-DiagnosticsRecord, the red REC badge): DIAG-RECORD again ends it")
      )
      (dg:sub "Native palettes (Agl:RibbonSkin \"Native\")")
      (dg:if-lines (Agl:RibbonSkin "Native"))
      (dg:sub "Web pages (Agl:RibbonSkin \"Web\")")
      (dg:if-lines (Agl:RibbonSkin "Web"))
      (dg:sub "What was done when since the plugin loaded (Agl:RibbonSkin \"Timeline\")")
      (dg:if-file (Agl:RibbonSkin "Timeline"))
      (dg:sub "What still shows a blue-grey of AutoCAD (Agl:RibbonSkin \"Hosted\")")
      (dg:if-file (Agl:RibbonSkin "Hosted"))
      (if (and (= 'STR (type pal)) (wcmatch pal "*CAcColorTheme #*"))
        (progn
          (dg:sub "The colour themes of AutoCAD in C++ (Agl:RibbonSkin \"Hosted\" \"Colors\")")
          (dg:if-file (Agl:RibbonSkin "Hosted" "Colors"))
        )
      )
    )
  )
)

;;;  The Start page of DynALisp (StartPage.cs of AggioCad.Windows.dll): a problem when it is on
;;;  and not shown (the plugin not loaded, the Start tab off or not found):
(defun dg:startpage (/ on lst)
  (setq on (= "1" (getenv "DynalispStartPage")))
  (dg:sub "Start page (Agl:StartPage)")
  (cond
    ((not Agl:StartPage)
     (if on
       (dg:bad "Start page is on, but AggioCad.Windows.dll is not loaded: the Start tab shows the page of AutoCAD")
       (dg:note "AggioCad.Windows.dll is not loaded: no Start page of AggioCad")
     )
    )
    (T
     (dg:if-lines (setq lst (Agl:StartPage)))
     (if on
       (progn
         (cond
           ((= 0 (getvar "STARTMODE"))
            (dg:bad "Start page is on, but the Start tab is off (STARTMODE 0): set STARTMODE to 1")
           )
           ((and (listp lst) (vl-some '(lambda (l) (and (= 'STR (type l)) (wcmatch l "found: no*,found: the browser*"))) lst))
            (dg:bad "Start page is on, but the Start tab was not found: send this report with the windows below")
           )
         )
         (dg:sub "The windows of the Start tab (Agl:StartPage \"Tree\")")
         (dg:if-file (Agl:StartPage "Tree"))
       )
     )
    )
  )
  (dg:activity)
)

;;;  Active time (Activity.cs of AggioCad.Windows.dll): what it counted and wrote (never the
;;;  drawings: their paths are the user's), a problem when it could not write its time; the
;;;  previews chosen on the Start page (Previews.cs), a note when one lost its picture or could
;;;  not be made:
(defun dg:activity (/ on lst)
  (setq on (= "1" (getenv "DynalispActivity")))
  (dg:sub "Active time (Agl:Activity)")
  (cond
    ((not Agl:Activity)
     (if on (dg:bad "Active time is on, but AggioCad.Windows.dll is not loaded: no time is counted"))
    )
    (T
     (dg:if-lines (setq lst (Agl:Activity)))
     (cond
       ((and on (/= "1" (getenv "DynalispStartPage")))
        (dg:note "Active time is on, but the Start page is off: no time is counted until it is on")
       )
       ;; a file of a newer format (a branch made after this one, a newer AggioCad): left as it is
       ((and (listp lst) (vl-some '(lambda (l) (and (= 'STR (type l)) (wcmatch l "Left as it is*"))) lst))
        (dg:bad "A file of the Start page was written by a newer AggioCad: it is left as it is (on a git clone, switch back to main or to a branch up to date with it)")
       )
       ((and on (listp lst) (vl-some '(lambda (l) (and (= 'STR (type l)) (wcmatch l "error:*"))) lst))
        (dg:bad "Active time could not count or write its time: see the error above")
       )
       ;; the timer ran, nothing counted: the test that held it back is in the ticks line
       ((and on (listp lst) (vl-some '(lambda (l) (and (= 'STR (type l)) (wcmatch l "ticks: *, counted 0;*"))) lst))
        (dg:note "Active time counted nothing this session: the ticks line above says why (work a few minutes in a saved drawing first)")
       )
     )
     (if (and (listp lst) (vl-some '(lambda (l) (and (= 'STR (type l)) (wcmatch l "previews error:*,previews without*"))) lst))
       (dg:note "A preview chosen on the Start page lost its picture or could not be made: see above; right-click the drawing and choose it again")
     )
    )
  )
)

;;;  The strings a diagnostic of the plugin returns (a list, or one string), indented:
(defun dg:if-lines (x)
  (cond
    ((= 'STR (type x)) (dg:add (strcat "    " x)))
    ((listp x) (foreach l x (dg:add (strcat "    " (dg:str l)))))
  )
)

;;;  The lines of the file a diagnostic of the plugin wrote ("<file> (<n> lines)"), indented,
;;;  800 at most; what it returned when it wrote none:
(defun dg:if-file (x / p f n)
  (if (and (= 'STR (type x)) (setq p (vl-string-position (ascii "(") x nil T)) (< 1 p))
    (setq f (substr x 1 (1- p)))
  )
  (if (and f (findfile f))
    (progn
      (setq n 0)
      (foreach l (dg:lines f 800) (dg:add (strcat "    " l)) (setq n (1+ n)))
      (if (= n 800) (dg:add "    ... (cut at 800 lines)"))
    )
    (dg:add (strcat "    " (dg:str x)))
  )
)

;;-------------------------=={ Running the sections }==------------------------;;

;;  (name function), in the order of the full report:
(setq dg:sections '(("AggioCad" dg:s-aggiocad)
                    ("AutoCAD" dg:s-autocad)
                    ("Conflicts" dg:s-conflicts)
                    ("Startup Suite" dg:s-suite)
                    ("Settings" dg:s-settings)
                    ("Reactors" dg:s-reactors)
                    ("Interface" dg:s-interface)
                    ("Drawing" dg:s-drawing)
                   )
)

;;;  The lines of a report of the sections secs (names of dg:sections), the problems at
;;;  the top:
(defun dg:report (secs / body)
  (setq dg:out   nil
        dg:probs nil
  )
  (foreach s dg:sections
    (if (member (car s) secs)
      (progn
        (setq dg:sect (car s))
        (dg:add "")
        (dg:add (strcat "== " (car s) " =="))
        (dg:try (cadr s))
      )
    )
  )
  (setq body (reverse dg:out))
  (append
    (list (strcat "AggioCad diagnostics - " (dg:now))
          (strcat "AggioCad " (Agl:InfoVersion) " - " (dg:str (vl-catch-all-apply 'dg:product nil)) " - " (getvar "DWGNAME"))
          ""
          (strcat "Problems found: " (itoa (length dg:probs)))
    )
    (mapcar '(lambda (p) (strcat "  [!] " p)) (reverse dg:probs))
    body
  )
)

;;;  Run one section, write it to %TEMP%\DynALisp Diagnostics\<name>.txt and open it:
(defun dg:one (name / dir pth)
  (setq dir (strcat (getenv "TEMP") "\\AggioCad Diagnostics"))
  (vl-mkdir dir)
  (if (setq pth (dg:write (strcat dir "\\" name ".txt") (dg:report (list name))))
    (dg:open pth)
    (princ (strcat "\n--> Unable to write in " dir))
  )
  (princ)
)

;;-------------------------=={ Full report and GitHub issue }==------------------------;;

;;;  Percent-encode a string for a URL (UTF-8):
(defun dg:hex (n) (strcat "%" (substr "0123456789ABCDEF" (1+ (lsh n -4)) 1) (substr "0123456789ABCDEF" (1+ (logand n 15)) 1)))
;;; Return str encoded for a URL: UTF-8, each byte that is not a letter, digit or -._~ as %XX.
(defun dg:url (str)
  (apply 'strcat
         (mapcar '(lambda (c)
                    (cond
                      ((or (< 47 c 58) (< 64 c 91) (< 96 c 123) (member c '(45 46 95 126))) (chr c))
                      ((< c 128) (dg:hex c))
                      ((< c 2048) (strcat (dg:hex (+ 192 (lsh c -6))) (dg:hex (+ 128 (logand c 63)))))
                      ((strcat (dg:hex (+ 224 (lsh c -12))) (dg:hex (+ 128 (logand (lsh c -6) 63))) (dg:hex (+ 128 (logand c 63)))))
                    )
                  )
                 (vl-string->list str)
         )
  )
)

;;;  The new issue page of DynALisp.bundle (*agl:gitrepo*), its title and text filled in: the
;;;  summary and the problems found (kept short: the whole report is in the zip):
(defun dg:issue (zip / body n)
  (setq body (strcat "**What happened:**\n\n(what you did, what you saw, what you expected)\n\n"
                     "**Report:** drag the file `" (vl-filename-base zip) ".zip` here.\n\n"
                     "### Summary\n"
                     "- AggioCad " (Agl:InfoVersion) (if (dg:git) (strcat " (git clone, " (dg:git) ")") "") "\n"
                     "- " (dg:str (vl-catch-all-apply 'dg:product nil)) ", " (vla-get-Version (dg:acad)) "\n"
                     "- Profile " (getvar "CPROFILE") ", reactors " (if (= "1" (getenv "DynalispReactors")) "on" "off") "\n\n"
                     "### Problems found (" (itoa (length dg:probs)) ")\n"
             )
        n    0
  )
  (foreach p (reverse dg:probs)
    (if (< (strlen body) 3500) (setq body (strcat body "- " p "\n") n (1+ n)))
  )
  (if (< n (length dg:probs)) (setq body (strcat body "- ... (" (itoa (- (length dg:probs) n)) " more in the report)\n")))
  (strcat "https://github.com/" *agl:gitrepo* "/issues/new?title="
          (dg:url (strcat "Diagnostics report - AggioCad " (Agl:InfoVersion) " - " (dg:str (vl-catch-all-apply 'dg:product nil))))
          "&body=" (dg:url (dg:anon body))
  )
)

;;;  The settings as Export settings writes them (AggioCad-Settings.txt, Name=Value), every
;;;  Dynalisp* setting, local ones included:
(defun dg:settingsfile (dir)
  (dg:write (strcat dir "\\" *agl:setsfile*)
            (cons "; AggioCad settings, written by Agl-Diagnostics"
                  (mapcar '(lambda (n) (strcat n "=" (dg:str (getenv n)))) (dg:setnames))
            )
  )
)

;;;  Zip the folder dir into dir.zip (PowerShell). Returns the zip, nil when it failed:
(defun dg:zip (dir / zip)
  (setq zip (strcat dir ".zip"))
  (if (findfile zip) (vl-file-delete zip))
  (dg:run (strcat "powershell -NoProfile -ExecutionPolicy Bypass -Command \"Compress-Archive -Path '"
                  (dg:repl dir "'" "''") "\\*' -DestinationPath '" (dg:repl zip "'" "''") "' -Force\""
          )
  )
  (if (findfile zip) zip)
)

;;;  Every section into a DynALisp Report <date> folder of %TEMP%, with the settings and the
;;;  User folder (without User\Start: the active time and the pins of the Start page are the
;;;  user's, never in a report); the folder zipped, the report opened, then the issue offered.
;;;  Run for Report a problem of the Start page (*dg:forissue*, set by the plugin), the report
;;;  and its zip are given back to the plugin (Agl:StartPageIssue), which opens the issue with
;;;  what the user wrote: nothing opened, nothing asked here.
(defun dg:full (/ dir rep zip forissue)
  (setq forissue *dg:forissue*
        *dg:forissue* nil
  )
  (princ "\nAggioCad diagnostics: checking AggioCad, AutoCAD and the drawing...")
  (setq dir (strcat (getenv "TEMP") "\\AggioCad Report " (menucmd "M=$(edtime,$(getvar,date),YYYY-MO-DD HHMMSS)")))
  (vl-mkdir dir)
  (cond
    ((not (setq rep (dg:write (strcat dir "\\Report.txt") (dg:report (mapcar 'car dg:sections)))))
     (princ (strcat "\n--> Unable to write in " dir))
     (if (and forissue Agl:StartPageIssue) (Agl:StartPageIssue nil nil))
    )
    (T
     (dg:settingsfile dir)
     (if (vl-file-directory-p *agl:user) (Agl:SetsCopy *agl:user (strcat dir "\\User")))
     (if (vl-file-directory-p (strcat dir "\\User\\Start")) (Agl:UserRmDir (strcat dir "\\User\\Start")))
     (setq zip (dg:zip dir))
     (if (and forissue Agl:StartPageIssue)
       (progn
         (Agl:StartPageIssue rep zip)
         (princ (strcat "\nReport ready: " (itoa (length dg:probs)) " problem(s) found, the issue opened in your browser."))
       )
       (dg:full-ask rep zip dir)
     )
    )
  )
  (princ)
)

;;;  The report opened, then the issue offered (Agl-Diagnostics run by hand):
(defun dg:full-ask (rep zip dir)
  (dg:open rep)
  (if
    (Agl:Ask (list (strcat "Report ready: " (itoa (length dg:probs)) " problem(s) found.")
                   "Send it to the AggioCad developer in a GitHub issue? The issue is public:"
                   "check the report first. The zip of the report then goes in the issue."
             )
             "Open issue"
             "Close"
    )
    (progn
      (dg:open (dg:issue (cond (zip) (dir))))
      (if zip
        (startapp "explorer" (strcat "/select,\"" zip "\""))
        (dg:open dir)
      )
      (princ (strcat "\nDrag " (vl-filename-base (cond (zip) (dir))) (if zip ".zip" "") " into the issue, describe the problem, then Submit."))
    )
    (princ (strcat "\nReport saved in " (cond (zip) (dir)) "."))
  )
)

;;-------------------------=={ Reactor events }==------------------------;;

;;;  Count the events of the drawing (the reactors of AggioCad run only on these events), and
;;;  time the work of the .NET plugins of DynALisp (on the idle of AutoCAD and on timers,
;;;  which no reactor sees), between two runs of Pst-DiagnosticsReactorEvents in the same
;;;  drawing, to see what makes a zoom or a pan slow. The events are counted by
;;;  Reactors.cs of AggioCad.Windows.dll ((Agl:ReactorEvents "Start"), then "Stop"), with
;;;  the reactors on or off; the plugins time their steps themselves ((Agl:RibbonWork), (Agl:SheetSets "Work")),
;;;  and the ribbon plugin also says each time AutoCAD did not answer for 100 ms or more.
;;;  *dg:worktest* is T while the plugins time a test started in this drawing.
(defun dg:events (/ res dir pth lines rbn sht)
  (cond
    ((or *dg:worktest* (and Agl:ReactorEvents (Agl:ReactorEvents)))
     (setq lines (list (strcat "AggioCad reactor events and plugin work - " (dg:now) " - " (getvar "DWGNAME")) ""))
     (cond
       ((and Agl:ReactorEvents (Agl:ReactorEvents))
        (setq res   (Agl:ReactorEvents "Stop")
              lines (append lines
                            (list (strcat "Reactor events during the test (" (rtos (/ (car res) 1000.0) 2 1) " s), the most frequent first:")
                                  "(the lispWillStart of this command is counted too)"
                            )
                    )
        )
        (foreach e (cdr res) (setq lines (append lines (list (strcat "  " (itoa (cdr e)) "  " (car e))))))
        (if (not (cdr res)) (setq lines (append lines (list "  none: no reactor ran while you worked"))))
       )
       ((setq lines (append lines (list "Reactor events: not counted (AggioCad.Windows.dll not loaded, or the count started in another drawing)."))))
     )
     (setq lines (append lines (list "")))
     (if *dg:worktest*
       (progn
         (setq rbn (if Agl:RibbonWork (vl-catch-all-apply 'Agl:RibbonWork nil))
               sht (if Agl:SheetSets (vl-catch-all-apply 'Agl:SheetSets (list "Work")))
         )
         (setq lines (append lines
                             (cond
                               ((vl-catch-all-error-p rbn) (list (strcat "AggioCad.Ribbon.dll: " (vl-catch-all-error-message rbn))))
                               ((= 'STR (type rbn)) (list (strcat "AggioCad.Ribbon.dll: " rbn)))
                               (rbn)
                               ((list "AggioCad.Ribbon.dll: not loaded, or no test started.")))
                             (list "")
                             (cond
                               ((vl-catch-all-error-p sht) (list (strcat "AggioCad.Startup.dll: " (vl-catch-all-error-message sht))))
                               ((= 'STR (type sht)) (list sht))
                               ((list "AggioCad.Startup.dll: not loaded, or no test started.")))
                     )
         )
       )
     )
     (setq *dg:worktest* nil)
     (setq dir (strcat (getenv "TEMP") "\\AggioCad Diagnostics"))
     (vl-mkdir dir)
     (if (setq pth (dg:write (strcat dir "\\Reactor Events.txt") lines))
       (dg:open pth)
       (princ (strcat "\n--> Unable to write in " dir))
     )
    )
    (T
     (if Agl:ReactorEvents (vl-catch-all-apply 'Agl:ReactorEvents (list "Start")))
     (if Agl:RibbonWork (vl-catch-all-apply 'Agl:RibbonWork (list "Start")))
     (if Agl:SheetSets (vl-catch-all-apply 'Agl:SheetSets (list "Work" "Start")))
     (setq *dg:worktest* t)
     (princ "\nCounting the events and timing the plugins: work the slow way (zoom, pan, draw) for about 20 s, then run Pst-DiagnosticsReactorEvents again in this drawing.")
    )
  )
  (princ)
)

;;-------------------------=={ Record }==------------------------;;

;;;  A recording in the background, for a bug that comes and goes (Recorder.cs of
;;;  AggioCad.Ribbon.dll): run once, it starts and a red REC badge stays over AutoCAD (the time
;;;  it has recorded, Bug now, Stop) while the user works as usual, for minutes or hours; run
;;;  again (or Stop on the badge), it ends and opens its file of %TEMP%\DynALisp Diagnostics.
;;;  Only the file names of the drawings are written, never their folder (dg:anon).
(defun dg:record (/ f)
  (cond
    ((not Agl:RibbonRecord)
     (princ "\nDiagnostics Record: AggioCad.Ribbon.dll is not loaded, nothing can be recorded.")
    )
    ((setq f (Agl:RibbonRecord))
     (setq f (Agl:RibbonRecord "Stop"))
     (princ "\nRecording stopped (the red REC badge is gone). Its file opens: send it, with the times you felt the bug.")
     (if (and f (findfile f)) (dg:open f))
    )
    ((and (setq f (Agl:RibbonRecord "Start")) (wcmatch f "error:*"))
     (princ (strcat "\nDiagnostics Record could not start: " f))
    )
    (T
     (princ "\nRECORDING IS ON: the red REC badge at the top right of AutoCAD shows it, with the time it has recorded.")
     (princ "\n  Work as usual. When the bug shows (zoom that jumps, pan that sticks), click Bug now on the badge.")
     (princ "\n  To turn it off: Stop on the badge, or DIAG-RECORD again. Closing AutoCAD ends it too.")
    )
  )
  (princ)
)

;;-------------------------=={ Witness }==------------------------;;

;;;  The witness files of AggioCad.Core (Installer\Core\Tests\Witness\Witness.lsp, see its
;;;  header): the Lisp code the C# of the core replaces run on the test files of the git clone,
;;;  what it gives zipped in %TEMP% and put on the clipboard, to be added to the tests. Only a
;;;  git clone has the Installer folder (the setup does not install it):
(defun dg:witness (/ f)
  (setq f (strcat *agl:repo "\\Installer\\Core\\Tests\\Witness\\Witness.lsp"))
  (if (findfile f)
    (load f)
    (princ "\nDiagnostics Witness: no Installer\\Core\\Tests\\Witness\\Witness.lsp here: only a git clone of AggioCad has it.")
  )
  (princ)
)

;;-------------------------=={ Commands }==------------------------;;

;;; Diagnostics
;;; Writes a full report of AggioCad, AutoCAD and the drawing with your settings and files, then offers to send it in a GitHub issue.
(defun c:Agl-Diagnostics () (dg:full))

;;; Diagnostics AggioCad
;;; Reports the version and installation of AggioCad, its startup, load errors and modules.
(defun c:Pst-DiagnosticsAggioCad () (dg:one "AggioCad"))

;;; Diagnostics AutoCAD
;;; Reports the AutoCAD product, Windows, the profile, system variables, paths, applications and bundles loaded.
(defun c:Pst-DiagnosticsAutocad () (dg:one "AutoCAD"))

;;; Diagnostics Conflicts
;;; Looks for other programs that redefine the AggioCad commands, aliases or startup, and their reactors.
(defun c:Pst-DiagnosticsConflicts () (dg:one "Conflicts"))

;;; Diagnostics Startup Suite
;;; Checks the Startup Suite and the aliases: missing files, commands not defined, aliases without a command.
(defun c:Pst-DiagnosticsSuite () (dg:one "Startup Suite"))

;;; Diagnostics Settings
;;; Lists the AggioCad settings and your files, and checks every data file AggioCad reads.
(defun c:Pst-DiagnosticsSettings () (dg:one "Settings"))

;;; Diagnostics Reactors
;;; Checks the AggioCad reactors of the drawing against their settings and lists every reactor.
(defun c:Pst-DiagnosticsReactors () (dg:one "Reactors"))

;;; Diagnostics Reactor Events
;;; Counts the events the drawing sends to the reactors between two runs, to find what slows AutoCAD.
(defun c:Pst-DiagnosticsReactorEvents () (dg:events))

;;; Diagnostics Record
;;; Records in the background what AutoCAD and AggioCad do, for a bug that comes and goes: a red REC badge shows it is on, run again or Stop to end it.
(defun c:Pst-DiagnosticsRecord () (dg:record))

;;; Diagnostics Interface
;;; Reports the colors of the interface and the file tabs: what AggioCad changes, when, and what still shows the colors of AutoCAD.
(defun c:Pst-DiagnosticsInterface () (dg:one "Interface"))

;;; Diagnostics Drawing
;;; Reports the units, spaces, draw order tables, layers, xrefs and objects of the drawing, and its regen time.
(defun c:Pst-DiagnosticsDrawing () (dg:one "Drawing"))

;;; Diagnostics Witness
;;; Takes the witness files of the .NET core: what the Lisp gives from its test files, zipped to send. In a git clone only.
(defun c:Pst-DiagnosticsWitness () (dg:witness))

(princ)
