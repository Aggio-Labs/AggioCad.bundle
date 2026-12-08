;; Witness.lsp - the witness files of DynALisp.Core: what the Lisp gives from the test files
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

;;  The C# of DynALisp.Core (Installer\Core\Data) gives what the Lisp code it replaces gives.
;;  This file runs that Lisp code, in AutoCAD, on the test files of In (each folder a case: a
;;  Contents and a User folder of their own), and writes what it gives: the witness files the
;;  tests of the Core (Installer\Core\Tests\WitnessTests.cs) compare the C# with, cell for cell
;;  and byte for byte. Not part of DynALisp: run it once when the Lisp it covers changes.
;;
;;  In AutoCAD, with DynALisp loaded, run Pst-DiagnosticsWitness (DIAG-WITNESS, a child of
;;  Dyl-Diagnostics), or paste on the command line:
;;
;;    (load (strcat *dyl:repo "\\Installer\\Core\\Tests\\Witness\\Witness.lsp"))
;;
;;  It writes %TEMP%\DynALisp Witness <date>.zip and puts it on the clipboard, to paste where
;;  it goes (Ctrl+V; the Explorer opens on the folder only when it could not be zipped): that zip, its
;;  files put in Installer\Core\Tests\Witness\Lisp, is the witness. Nothing of the drawing or
;;  the files of DynALisp is read or changed, and the settings are given back as they were (the
;;  Dynalisp* user settings of Dyl-Settings are set for a moment to each state of wt:setenvs,
;;  then each one put back, or deleted again when it was not there): each case is a copy of its folder in
;;  %TEMP%, the Lisp pointed at it for a moment (*dyl:contents, *dyl:user, *dyl:dylres,
;;  *dyl:res, *dyl:alias) and given back its own folders after, the reads kept dropped. The
;;  files are read by the Lisp itself (Dyl:Data, Dyl:DataHead, Dyl:AsmDefs, Dyl:AsmRead,
;;  Dyl:HatchDefs, Dyl:MatDefs, Dyl:MatBoth, Dyl:AsmPats, and Dyl:AsmShows of the Core
;;  hidden meanwhile), so the C# is compared with the
;;  Lisp, never with itself.
;;
;;  What is written, each line its cells divided by (chr 31), nil as (chr 30), a section by a
;;  line #name (UTF-8):
;;    Info.txt      the list separator of Windows, the code page, the version of AutoCAD
;;    Probes.txt    the functions of AutoLISP on the names of In\Probes.csv: the CamelCase of
;;                  the presets, strcase, <, acad_strlsort, vl-sort; distof on the texts of
;;                  wt:nums, rtos and Remote>>Dyl:MaterialNumP on the numbers of wt:reals
;;                  with each DIMZIN of wt:dimzins
;;    Settings.txt  each state of wt:setstates, read by Dyl-Settings (Dyl:SetRead): its user
;;                  settings, the parts loaded (the groups of wt:sethave), DIMZIN and the file
;;                  of PrepSuite.csv (In\Prep-*.csv); what the window of Lisp gave in each
;;                  (Dyl:SetWinVals, removed with it) is kept in Kept\Settings.txt;
;;                  with the lists of the choices, the inputs of this AutoCAD (git clone,
;;                  profile, product key) and each file of PrepSuite.csv read (MAJ:PrepRead)
;;    Reactors.txt  what the reactors read and make of it (wt:reactors): wcmatch, atoi and
;;                  snvalid on the probes of In, the layer keys of In\LayerKeys-*.csv read and
;;                  what each gives in the drawing in each phase, the keys of the kinds of
;;                  objects, the phases of In\Phase-*.csv in each language, what a layer
;;                  becomes in a phase, the rules of In\DrawOrder-*.csv and the level they give
;;    <case>\Witness.txt   for each preset tool: its file, header, rows, defaults, rows
;;                  cleaned, presets read and their commands; the groups and their case; the
;;                  aliases; the assemblies (defaults, read and fixed, in the units of
;;                  wt:factors and back); the hatch presets and the materials (defaults,
;;                  read and fixed); what the Quick Draw window shows of each assembly (in
;;                  each drawing of wt:setups); the presets of Quick Shape read with their
;;                  fix (qstab); the presets of Quick Draw read with their fix (qdtab);
;;                  then whether each one was written
;;    <case>\User\  the files written (Remote>>Dyl:PresetWrite, Remote>>Dyl:GroupsWriteOf,
;;                  Dyl:AliasWrite), as they are on disk

;;  The tools, in the order they are read and written:
(setq wt:keys '("QuickShape" "QuickDrawAssembly" "QuickDraw" "Material" "HatchPreset"))

;;  A fix that leaves each row as it is (the fix of each tool comes with its tab):
(defun wt:id (r) r)
;;  The texts read as numbers (distof), the numbers written as texts (rtos) with each DIMZIN,
;;  and the units the assemblies are drawn in (the drawing units in a millimetre, see
;;  Dyl:QuickDrawAsmFactor):
(setq wt:nums    '("5" ".5" "5." "-1.5" "+2" "1,5" "" "a" " 5" "5 " "1e3" "1E-2" "1/2" "0" "-0"
                   "12.70" "007" "1.2.3" "--1" "e5" "5e" "1'" "15.9" "0.62598425" "1 1/2" "2'6\""
                  )
      wt:reals   (list 0.0 0.5 -0.5 1.0 2.5 10.0 0.125 2.675 1.005 15.9 0.62598425 -0.00001 123456.789
                       0.1 0.3 (* 15.9 (/ 0.001 0.0254)) (* 89.0 (/ 0.001 0.0254)) (/ 1.0 3.0) 1e-9
                       99.99999999 0.05 0.015 12.7 38.1 -0.004 0.0005 1e15
                 )
      wt:dimzins '(0 3 4 8 12)
      wt:factors (list (list "inch" (/ 0.001 0.0254)) (list "metre" (/ 0.001 1.0)))
)

;;  The value v of a number as the C# writes it (15 decimals, DIMZIN 0 set by the caller):
(defun wt:num (v) (if v (rtos v 2 15)))

;;  A cell: nil as (chr 30), T as "T", a string as it is:
(defun wt:cell (x)
  (cond
    ((null x) (chr 30))
    ((= x T) "T")
    ((= 'STR (type x)) x)
    ((vl-princ-to-string x))
  )
)

;;  A row, its cells divided by (chr 31); nil as (chr 30):
(defun wt:line (lst / s)
  (if lst
    (progn
      (setq s (wt:cell (car lst)))
      (foreach x (cdr lst) (setq s (strcat s (chr 31) (wt:cell x))))
      s
    )
    (chr 30)
  )
)

(defun wt:put (s) (setq wt:out (cons s wt:out)))
(defun wt:sec (name) (wt:put (strcat "#" name)))
(defun wt:rows (name rows)
  (wt:sec name)
  (foreach r rows (wt:put (wt:line r)))
)

;;  The lines put written to the file f (UTF-8), then forgotten:
(defun wt:write (f / des)
  (if (setq des (open f "w" "utf8"))
    (progn
      (foreach l (reverse wt:out) (write-line l des))
      (close des)
    )
  )
  (setq wt:out nil)
)

;;  A path relative to the folder of the case (wt:root):
(defun wt:rel (p)
  (if (and p (= (strcase (strcat wt:root "\\")) (strcase (substr p 1 (1+ (strlen wt:root))))))
    (substr p (+ 2 (strlen wt:root)))
    p
  )
)

;;  The folder from copied to the folder to, its sub-folders too:
(defun wt:copy (from to)
  (Dyl:UserMkdir to)
  (foreach f (vl-directory-files from nil 1)
    (vl-file-copy (strcat from "\\" f) (strcat to "\\" f))
  )
  (foreach d (vl-directory-files from nil -1)
    (if (not (member d '("." "..")))
      (wt:copy (strcat from "\\" d) (strcat to "\\" d))
    )
  )
)

;;  Info.txt:
(defun wt:info (core)
  (wt:sec "info")
  (wt:put (wt:line (list "sep" (cond ((vl-registry-read "HKEY_CURRENT_USER\\Control Panel\\International" "sList")) (",")))))
  (wt:put (wt:line (list "codepage" (getvar "SYSCODEPAGE"))))
  (wt:put (wt:line (list "acadver" (getvar "ACADVER"))))
  (wt:put (wt:line (list "core" core)))
  (wt:write (strcat wt:outdir "\\Info.txt"))
)

;;  Probes.txt:
(defun wt:probes ()
  (wt:sec "camel")
  (foreach p wt:names (wt:put (wt:line (list p (Remote>>Dyl:PresetCamel p)))))
  (wt:sec "strcase")
  (foreach p wt:names (wt:put (wt:line (list p (strcase p) (strcase p T)))))
  (wt:sec "less")
  (foreach a wt:names
    (foreach b wt:names (wt:put (wt:line (list a b (< a b)))))
  )
  (wt:rows "strlsort" (list (acad_strlsort wt:names)))
  (wt:rows "sort" (list (vl-sort wt:names '<)))
  (setvar "DIMZIN" 0)
  (wt:sec "distof")
  (foreach s wt:nums (wt:put (wt:line (list s (wt:num (distof s 2))))))
  (wt:sec "rtos")
  (foreach dz wt:dimzins
    (setvar "DIMZIN" dz)
    (foreach n '(0 2 4 8)
      (foreach v wt:reals
        (wt:put (wt:line (list (itoa dz) (itoa n) (rtos v 2 n) (Remote>>Dyl:MaterialNumP v n))))
      )
    )
  )
  (setvar "DIMZIN" wt:dimzin)
  (wt:write (strcat wt:outdir "\\Probes.txt"))
)

;;  The tool key of the case: what is read, the presets read kept in wt:reads for the writes:
(defun wt:preset (key / fle defs read)
  (setq fle (Remote>>Dyl:PresetFile key))
  (wt:put (strcat "#" key " file" (chr 31) (wt:cell (wt:rel fle))))
  (wt:rows (strcat key " head") (list (Remote>>Dyl:CsvHead fle)))
  (wt:rows (strcat key " csv") (Remote>>Dyl:PresetCsv key))
  (setq wt:defcache nil
        defs        (Remote>>Dyl:MaterialDefsOf key 'wt:id 'wt:defcache nil)
  )
  (wt:rows (strcat key " defs") defs)
  (wt:rows (strcat key " clean") (Remote>>Dyl:PresetClean key (Remote>>Dyl:PresetCsv key) nil))
  (setq *pst:readcache* nil
        read            (Remote>>Dyl:PresetRead key defs 'wt:id)
  )
  (wt:rows (strcat key " read") read)
  (wt:sec (strcat key " commands"))
  (foreach r read (wt:put (wt:cell (Remote>>Dyl:PresetCommand key (car r)))))
  (setq wt:reads (cons (cons key read) wt:reads))
)

;;  The assemblies of the case (Apps\Draw\Dyl-QuickDraw.lsp): the defaults, the assemblies
;;  read and fixed, then their layers in the units of each drawing of wt:factors (8 decimals,
;;  with DIMZIN 0 and 8) and back in millimetres (4 decimals):
(defun wt:assemblies (/ defs read sc)
  (setq *qd:asmdefs*    nil
        *qd:asmcache*   nil
        *pst:readcache* nil
        *mt:defcache*   nil
        *hp:defcache*   nil
        defs            (Dyl:QuickDrawAsmDefs)
        read            (Remote>>Dyl:PresetRead "QuickDrawAssembly" defs 'Dyl:QuickDrawAsmFix)
  )
  (wt:rows "assemblies defs" defs)
  (wt:rows "assemblies read" read)
  (foreach dz '(0 8)
    (setvar "DIMZIN" dz)
    (foreach f wt:factors
      (setq sc (mapcar '(lambda (r) (Dyl:QuickDrawAsmScale r (cadr f) 8)) read))
      (wt:rows (strcat "assemblies " (car f) " " (itoa dz)) (mapcar '(lambda (r) (list (car r) (nth 3 r))) sc))
      (wt:rows (strcat "assemblies " (car f) " " (itoa dz) " back")
               (mapcar '(lambda (r) (list (car r) (nth 3 (Dyl:QuickDrawAsmScale r (/ 1.0 (cadr f)) 4)))) sc)
      )
    )
  )
  (setvar "DIMZIN" wt:dimzin)
  (setq *qd:asmdefs* nil *qd:asmcache* nil *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil)
)

;;  The hatch presets and the materials of the case (Remote\Dyl-Materials.lsp): whether its
;;  materials file is one of DynALisp 1.1 (split by the Lisp alone, never here), then with
;;  DIMZIN 0 and 4 the defaults fixed and both read, fixed and cleaned:
(defun wt:materials (/ old b)
  (setq *pst:readcache* nil
        *mt:defcache*   nil
        *hp:defcache*   nil
        *mt:oldstamp*   nil
        old             (Remote>>Dyl:MaterialOld-p)
  )
  (wt:put (strcat "#materials old" (chr 31) (wt:cell old)))
  (foreach dz '(0 4)
    (setvar "DIMZIN" dz)
    (setq *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil)
    (wt:rows (strcat "materials hatch defs " (itoa dz)) (Remote>>Dyl:HatchPresetDefs))
    (wt:rows (strcat "materials defs " (itoa dz)) (Remote>>Dyl:MaterialRowDefs))
    (if (not old)
      (progn
        (setq b (Remote>>Dyl:MaterialBoth))
        (wt:rows (strcat "materials hatch read " (itoa dz)) (car b))
        (wt:rows (strcat "materials read " (itoa dz)) (cadr b))
      )
    )
  )
  (setvar "DIMZIN" wt:dimzin)
  (setq *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil *mt:oldstamp* nil)
)

;;  The drawings what the Quick Draw window shows is made for: (name MEASUREMENT INSUNITS
;;  LUNITS LUPREC DIMZIN), set for a moment:
(setq wt:setups '(("metric" 1 4 2 4 0) ("imperial" 0 1 2 3 8)))

;;  The units of the pattern p (upper case) in the witness, as Remote>>Dyl:MaterialPatUnits
;;  gives them, never those of the .pat files of this computer (its folders): Metric for a name
;;  with ISO or starting with AR-, none for a name starting with NO, else Imperial:
(defun wt:pat (p)
  (cond
    ((wcmatch p "*ISO*,AR-*") (cons "Metric" (strcat "C:\\Pat\\" p ".pat")))
    ((wcmatch p "NO*") nil)
    ((cons "Imperial" "C:\\Pat\\acad.pat"))
  )
)

;;  A text with its newlines as (chr 29), so it holds on one line:
(defun wt:nl (x) (if (= 'STR (type x)) (vl-string-translate "\n" (chr 29) x) x))

;;  What the Quick Draw window shows of each assembly of the case (Dyl:QuickDrawAsmShow), read
;;  as the window reads them (pst:mats, qd:mrows), in each drawing of wt:setups, at the drawing
;;  scale 1:50 (its value written first: the scale list of the drawing may not have it); not
;;  for a materials file of DynALisp 1.1 (split by the Lisp alone):
(defun wt:shows (/ saved pst:mats qd:mrows)
  (setq saved (mapcar 'getvar '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE")))
  (vl-catch-all-apply 'setvar '("CANNOSCALE" "1:50"))
  (setvar "DIMZIN" 0)
  (wt:put (strcat "#shows scale" (chr 31) (wt:cell (wt:num (getvar "CANNOSCALEVALUE")))))
  (setq *mt:oldstamp* nil)
  (if (Remote>>Dyl:MaterialOld-p)
    (wt:sec "shows lisp")
    (foreach s wt:setups
      (mapcar 'setvar '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN") (cdr s))
      (setq *pst:readcache* nil
            *mt:defcache*   nil
            *hp:defcache*   nil
            *qd:asmdefs*    nil
            *qd:asmcache*   nil
            *mt:patunits*   nil
            pst:mats        (Remote>>Dyl:MaterialRead)
            qd:mrows        (cadr (Remote>>Dyl:MaterialBoth))
      )
      (foreach h (car (Remote>>Dyl:MaterialBoth))
        (setq *mt:patunits* (cons (cons (strcat (strcase (nth 3 h)) "|" (itoa (getvar "MEASUREMENT"))) (wt:pat (strcase (nth 3 h))))
                                  *mt:patunits*
                            )
        )
      )
      (wt:rows (strcat "shows " (car s))
               (mapcar '(lambda (a) (mapcar 'wt:nl (cons (car a) (Dyl:QuickDrawAsmShow a)))) (Dyl:QuickDrawAsmReadAll))
      )
    )
  )
  (mapcar '(lambda (v x) (vl-catch-all-apply 'setvar (list v x))) '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE") saved)
  (setvar "DIMZIN" wt:dimzin)
  (setq *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil *qd:asmdefs* nil *qd:asmcache* nil *mt:patunits* nil *mt:oldstamp* nil)
)

;;  The shapes the witness finds in the libraries (Dyl:QuickShapeList, "Library|Block"), never
;;  those of this computer: two libraries, names with "-", "." and a space; Stud-2x8 and
;;  HSS-4x4-0.25 of the defaults in none (missing):
(setq wt:shapes '("Shapes|Stud-2x4" "Shapes|Stud-2x6" "Shapes|Brick-Modular" "Shapes|CMU-8" "Other|Block A"
                  "Other|HSS-4x4-0.5"
                 )
)

;;  Quick Shape (Apps\Draw\Dyl-QuickShape.lsp) in each drawing of wt:setups, at the drawing
;;  scale 1:50, with the layer keys of the case and the shapes of wt:shapes: its default
;;  presets (*qs:defaults*, made again from *qs:defrows* on the materials of the case) and its
;;  presets read (Dyl:QuickShapeRead, through its fix). Section qstab; nothing without Quick
;;  Shape (turned off in the Startup Suite); not for a materials file of DynALisp 1.1 (split by
;;  the Lisp alone) nor a default file missing (the defaults of the code: the Core reads
;;  none). Its window is in .NET (Dyl:ShapeWindow): the sections of what the preset engine
;;  gave it and got back (qstab vals, qstab edit) are kept in Witness\Kept, taken on
;;  2026-12-02 before its Lisp was removed, and the layer keys and shapes written here are
;;  those they were taken with:
(defun wt:qstab (/ saved *lk:file* *lk:readcache*)
  (if Dyl:QuickShapeRead
    (progn
      (setq saved     (mapcar 'getvar '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE"))
            *lk:file* (strcat *dyl:dylres "\\LayerKeys.csv")
      )
      (vl-catch-all-apply 'setvar '("CANNOSCALE" "1:50"))
      (setvar "DIMZIN" 0)
      (wt:put (strcat "#qstab scale" (chr 31) (wt:cell (wt:num (getvar "CANNOSCALEVALUE")))))
      (wt:rows "qstab layerkeys" (mapcar '(lambda (k) (list (car k))) (Remote>>Dyl:LayerKeyRead)))
      (wt:rows "qstab shapes" (mapcar 'list wt:shapes))
      (setq *mt:oldstamp* nil *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil)
      (if (or (Remote>>Dyl:MaterialOld-p)
              (not (findfile (Remote>>Dyl:PresetDefault "HatchPreset")))
              (not (findfile (Remote>>Dyl:PresetDefault "Material")))
          )
        (wt:sec "qstab lisp")
        (foreach s wt:setups
          (mapcar 'setvar '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN") (cdr s))
          (setq *pst:readcache* nil
                *mt:defcache*   nil
                *hp:defcache*   nil
                *qs:defaults*   (mapcar 'Dyl:QuickShapeDefault *qs:defrows*)
          )
          (wt:rows (strcat "qstab defs " (car s)) *qs:defaults*)
          (wt:rows (strcat "qstab read " (car s)) (Dyl:QuickShapeRead))
        )
      )
      (mapcar '(lambda (v x) (vl-catch-all-apply 'setvar (list v x))) '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE") saved)
      (setvar "DIMZIN" wt:dimzin)
      (setq *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil *mt:oldstamp* nil)
    )
  )
)

;;  What Quick Draw keeps of the assemblies dropped, for the session too (Remote>>Dyl:SessionKept):
(defun wt:qdfresh ()
  (setq *qd:asmdefs* nil *qd:asmcache* nil *qd:asmsorted* nil *qd:asmshows* nil)
  (vl-bb-set '*dyl:sessionkeys*
             (vl-remove-if '(lambda (x) (member (car x) '(*qd:asmreadbb* *qd:asmshowsbb*))) (vl-bb-ref '*dyl:sessionkeys*))
  )
)

;;  Quick Draw (Apps\Draw\Dyl-QuickDraw.lsp) in each drawing of wt:setups, at the drawing
;;  scale 1:50, with the layer keys of the case and the units of the patterns of wt:pat: its
;;  default presets (*qd:defaults*, made again from *qd:defrows* on the materials of the case)
;;  and its presets read (Dyl:QuickDrawRead, through its fix). Section qdtab; nothing without
;;  Quick Draw (turned off in the Startup Suite); not for a materials file of DynALisp 1.1
;;  (split by the Lisp alone) nor a default file missing (the defaults of the code: the Core
;;  reads none). Its window is in .NET (Dyl:QuickDrawWindow): the sections of what the preset
;;  engine gave it and got back (qdtab vals, qdtab edit) are kept in Witness\Kept, taken on
;;  2026-12-08 before its Lisp was removed, and the layer keys written here are those they
;;  were taken with:
(defun wt:qdtab (/ saved *lk:file* *lk:readcache*)
  (if Dyl:QuickDrawRead
    (progn
      (setq saved     (mapcar 'getvar '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE"))
            *lk:file* (strcat *dyl:dylres "\\LayerKeys.csv")
      )
      (vl-catch-all-apply 'setvar '("CANNOSCALE" "1:50"))
      (setvar "DIMZIN" 0)
      (wt:put (strcat "#qdtab scale" (chr 31) (wt:cell (wt:num (getvar "CANNOSCALEVALUE")))))
      (wt:rows "qdtab layerkeys" (mapcar '(lambda (k) (list (car k))) (Remote>>Dyl:LayerKeyRead)))
      (setq *mt:oldstamp* nil *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil)
      (if (or (Remote>>Dyl:MaterialOld-p)
              (not (findfile (Remote>>Dyl:PresetDefault "HatchPreset")))
              (not (findfile (Remote>>Dyl:PresetDefault "Material")))
          )
        (wt:sec "qdtab lisp")
        (foreach s wt:setups
          (mapcar 'setvar '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN") (cdr s))
          (setq *pst:readcache* nil
                *mt:defcache*   nil
                *hp:defcache*   nil
                *qd:defaults*   (mapcar 'Dyl:QuickDrawDefault *qd:defrows*)
          )
          (wt:qdfresh)
          (wt:rows (strcat "qdtab defs " (car s)) *qd:defaults*)
          (wt:rows (strcat "qdtab read " (car s)) (Dyl:QuickDrawRead))
        )
      )
      (mapcar '(lambda (v x) (vl-catch-all-apply 'setvar (list v x))) '("MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "CANNOSCALE") saved)
      (setvar "DIMZIN" wt:dimzin)
      (setq *pst:readcache* nil *mt:defcache* nil *hp:defcache* nil *mt:oldstamp* nil)
      (wt:qdfresh)
    )
  )
)

;;  The groups of the case, and the case of the names of the probes in them:
(defun wt:groups ()
  (wt:rows "groups preset" (mapcar 'list (Remote>>Dyl:GroupsOf nil)))
  (wt:rows "groups material" (mapcar 'list (Remote>>Dyl:GroupsOf "Material")))
  (wt:rows "groups defaults preset" (mapcar 'list (Remote>>Dyl:GroupsDefaultsOf nil)))
  (wt:rows "groups defaults material" (mapcar 'list (Remote>>Dyl:GroupsDefaultsOf "Material")))
  (wt:sec "groups case")
  (foreach g (append '("wall" "SECTION" "concrete" "INSULATION") wt:names)
    (wt:put (wt:line (list g (Remote>>Dyl:GroupCaseOf g nil) (Remote>>Dyl:GroupCaseOf g "Material"))))
  )
)

;;  The aliases of the case, and those of each command:
(defun wt:aliases (/ cmds)
  (setq wt:als (Dyl:AliasRead))
  (wt:rows "aliases read" (mapcar '(lambda (p) (list (car p) (cdr p))) wt:als))
  (foreach p wt:als (if (not (member (cdr p) cmds)) (setq cmds (cons (cdr p) cmds))))
  (wt:sec "aliases of")
  (foreach c (reverse cmds) (wt:put (wt:line (cons c (Dyl:AliasesOf c wt:als)))))
)

;;  The settings of Dyl-Settings (Settings region of dynalisp.mnl): the Dynalisp* user settings
;;  it reads, set for a moment to each state of wt:setenvs (nil: none), then given back as they
;;  were (a setting that was not there deleted again):
(setq wt:setnames '("DynalispUnitsImperial" "DynalispUnitsMetric" "DynalispGridImperial" "DynalispGridMetric"
                    "DynalispPhaseAuto" "DynalispDrawOrderAuto" "DynalispPrepRedefine" "DynalispInterface"
                    "DynalispBackground" "DynalispLayoutBackground" "DynalispFileTabColors"
                    "DynalispPaletteColors" "DynalispRibbonColors" "DynalispDisplayOn" "DynalispPrefProfile"
                    "DynalispPrefClass" "DynalispPrefUnits" "DynalispPrefLanguage" "DynalispPrefCustomDict"
                    "DynalispReactors" "DynalispSettingsSync" "DynalispSetupOn" "DynalispSysVarOn"
                    "DynalispShrinkGapImperial" "DynalispShrinkGapMetric" "DynalispAutoUpdate"
                    "DynalispLayerKeyUpdate" "DynalispLayerKeyKeep" "DynalispObjectKeys" "DynalispCleanStartup"
                    "DynalispLanguage" "DynalispRevisionSync" "DynalispSheetSetReopen" "DynalispStartPage"
                    "DynalispActivity" "DynalispConvertedUnits" "DynalispConvertedLength"
                    "DynalispConvertedArea" "DynalispConvertedPrecision"
                   )
      wt:setenvs  '(("empty")
                    ("on" ("DynalispUnitsImperial" . "ImperialSixteenthIn") ("DynalispUnitsMetric" . "MetricTenthMm")
                     ("DynalispGridImperial" . "Foot") ("DynalispGridMetric" . "Meter") ("DynalispPhaseAuto" . "1")
                     ("DynalispDrawOrderAuto" . "1") ("DynalispPrepRedefine" . "1") ("DynalispInterface" . "Midnight")
                     ("DynalispBackground" . "White") ("DynalispLayoutBackground" . "Black")
                     ("DynalispFileTabColors" . "Sheet set") ("DynalispDisplayOn" . "1") ("DynalispPrefProfile" . "1")
                     ("DynalispPrefClass" . "OmniClass") ("DynalispPrefUnits" . "Imperial")
                     ("DynalispPrefLanguage" . "German") ("DynalispPrefCustomDict" . "1") ("DynalispReactors" . "1")
                     ("DynalispSettingsSync" . "1") ("DynalispSetupOn" . "1") ("DynalispSysVarOn" . "1")
                     ("DynalispShrinkGapImperial" . "0.5") ("DynalispShrinkGapMetric" . "10")
                     ("DynalispAutoUpdate" . "1") ("DynalispLayerKeyUpdate" . "1") ("DynalispLayerKeyKeep" . "1")
                     ("DynalispObjectKeys" . "1") ("DynalispCleanStartup" . "1") ("DynalispLanguage" . "French")
                     ("DynalispRevisionSync" . "1") ("DynalispSheetSetReopen" . "1") ("DynalispStartPage" . "1")
                     ("DynalispActivity" . "1") ("DynalispConvertedUnits" . "1") ("DynalispConvertedLength" . "ft")
                     ("DynalispConvertedArea" . "ac") ("DynalispConvertedPrecision" . "3")
                    )
                    ("odd" ("DynalispUnitsImperial" . "metricmm") ("DynalispUnitsMetric" . "Nope")
                     ("DynalispGridImperial" . "") ("DynalispGridMetric" . "Centimeter") ("DynalispPhaseAuto" . "0")
                     ("DynalispDrawOrderAuto" . "yes") ("DynalispPrepRedefine" . "1 ")
                     ("DynalispInterface" . "DynALisp Neutral") ("DynalispBackground" . "Default")
                     ("DynalispLayoutBackground" . "Default") ("DynalispFileTabColors" . "project")
                     ("DynalispDisplayOn" . "1") ("DynalispPrefProfile" . "0") ("DynalispPrefClass" . "Uniformat")
                     ("DynalispPrefUnits" . "Metric") ("DynalispPrefLanguage" . "") ("DynalispPrefCustomDict" . "1")
                     ("DynalispReactors" . "1") ("DynalispSettingsSync" . "0") ("DynalispShrinkGapImperial" . "1/2")
                     ("DynalispShrinkGapMetric" . "-5") ("DynalispLayerKeyKeep" . "1") ("DynalispLanguage" . "Klingon")
                     ("DynalispConvertedLength" . "M") ("DynalispConvertedArea" . "m2")
                     ("DynalispConvertedPrecision" . "9") ("DynalispStartPage" . "1") ("DynalispActivity" . "0")
                    )
                    ("legacy" ("DynalispPaletteColors" . "Nope") ("DynalispRibbonColors" . "DynALisp")
                     ("DynalispBackground" . "Black") ("DynalispLayoutBackground" . "White")
                     ("DynalispFileTabColors" . "Project") ("DynalispPrefLanguage" . "French")
                     ("DynalispPrefClass" . "MasterFormat") ("DynalispLanguage" . "English")
                     ("DynalispShrinkGapImperial" . "1e3") ("DynalispShrinkGapMetric" . "0.004")
                     ("DynalispConvertedPrecision" . "") ("DynalispConvertedLength" . "mi")
                     ("DynalispLayerKeyUpdate" . "0") ("DynalispLayerKeyKeep" . "0")
                    )
                    ("legacy2" ("DynalispInterface" . "") ("DynalispPaletteColors" . "DynALisp Neutral")
                     ("DynalispRibbonColors" . "Forest") ("DynalispShrinkGapImperial" . "2.675")
                     ("DynalispShrinkGapMetric" . "123456.789")
                    )
                   )
      ;;  What the window greys out when it is not loaded, by group: the functions it checks
      ;;  (a Remote file of Modules\Dynalisp, a command turned off in Dyl-Suite, a .NET plugin)
      ;;  and the lists of that file, hidden together for the states that do not have the group:
      wt:sethave  '(("setup" Remote>>Dyl:SetupDefault Remote>>Dyl:SetupDefaultSet Remote>>Dyl:SetupOn-p
                     Remote>>Dyl:SetupOnSet *ds:units* *ds:grids*
                    )
                    ("phase" Remote>>Dyl:PhaseAuto-p Remote>>Dyl:PhaseAutoSet)
                    ("draworder" Remote>>Dyl:DrawOrderAuto-p Remote>>Dyl:DrawOrderAutoSet)
                    ("layerkey" Remote>>Dyl:ObjectKeysAuto-p Remote>>Dyl:ObjectKeysAutoSet Remote>>Dyl:LayerKeyMatch
                     Remote>>Dyl:LayerKeyMatchSet
                    )
                    ("display" Remote>>Dyl:DisplayPref Remote>>Dyl:DisplayOn-p Remote>>Dyl:DisplayOnSet
                     Remote>>Dyl:DisplayPrefSet Remote>>Dyl:DisplayNames
                    )
                    ("prefs" Remote>>Dyl:PrefGet Remote>>Dyl:PrefOn-p Remote>>Dyl:PrefCustomOn-p *fp:prefs*)
                    ("sysvar" Remote>>Dyl:SysVarOn-p Remote>>Dyl:SysVarOnSet)
                    ("revisions" Remote>>Dyl:RevSyncOn-p Remote>>Dyl:RevSyncSet)
                    ("shrinkwrap" Remote>>Dyl:ShrinkwrapStep)
                    ("cmdphase" c:Dyl-LayerPhase)
                    ("cmddraworder" c:Dyl-DrawOrder)
                    ("cmdobjectkeys" c:Dyl-ObjectLayerKeys)
                    ("cmdsysvars" c:Dyl-SysVars)
                    ("cmdrevblocks" c:Pst-RevisionTitleBlocks)
                    ("cleanstartup" Dyl:CleanStartup)
                    ("sheetsets" Dyl:SheetSets)
                    ("converted" Dyl:ConvertedUnits)
                    ("startpage" Dyl:StartPage)
                    ("activity" Dyl:Activity)
                    ("filetabs" Dyl:RibbonFileTabs)
                   )
      ;;  Each state taken: (ENV HAVE DIMZIN PREP), HAVE all (as this AutoCAD has them), none, or
      ;;  half (every other group of wt:sethave hidden), PREP the file In\Prep-<PREP>.csv:
      wt:setstates '(("empty" "all" 0 "default") ("empty" "none" 0 "default") ("on" "all" 0 "default")
                     ("on" "none" 0 "default") ("on" "half" 0 "comma") ("on" "all" 8 "default")
                     ("odd" "all" 0 "tab") ("odd" "half" 4 "default") ("odd" "none" 0 "missing")
                     ("legacy" "all" 0 "default") ("legacy" "all" 8 "quoted") ("legacy2" "all" 3 "default")
                     ("legacy2" "half" 0 "default")
                    )
      ;;  The files of PrepSuite.csv read (In\Prep-<name>.csv; missing: there is none):
      wt:setpreps  '("default" "comma" "tab" "quoted" "missing")
)

;;  The key and the label of a choice (key label ...):
(defun wt:two (r) (list (car r) (cadr r)))

;;  A value of a window on one line: S and its text, L and its items:
(defun wt:val (v / x)
  (setq x (cdr v))
  (if (= 'STR (type x))
    (wt:put (wt:line (list (car v) "S" (wt:nl x))))
    (wt:put (wt:line (cons (car v) (cons "L" (mapcar 'wt:nl x)))))
  )
)

;;  The user setting name set to val; nil: deleted (where setenv keeps it), "" when it cannot be:
(defun wt:setenv (name val)
  (if val
    (setenv name val)
    (progn
      (vl-registry-delete (strcat "HKEY_CURRENT_USER\\" (vlax-product-key) "\\FixedProfile\\General") name)
      (if (getenv name) (setenv name ""))
    )
  )
)

;;  The groups of wt:sethave the state have hides:
(defun wt:sethidden (have / i)
  (setq i -1)
  (cond
    ((= "none" have) wt:sethave)
    ((= "half" have) (vl-remove-if '(lambda (g) (= 0 (rem (setq i (1+ i)) 2))) wt:sethave))
  )
)

;;  One state (ENV HAVE DIMZIN PREP): its user settings set, the functions and lists of the
;;  groups hidden made locals of a function made for it (so they come back when it ends, even
;;  on an error), then read by Dyl-Settings (Dyl:SetRead): section "set in <state>", what
;;  it was given (the values its window was given, "set vals <state>", are in Kept, taken
;;  before the window of Lisp was removed):
(defun wt:setstate (s / name hide)
  (setq name (strcat (car s) " " (cadr s) " " (itoa (caddr s)) " " (cadddr s))
        hide (apply 'append (mapcar 'cdr (wt:sethidden (cadr s))))
  )
  (foreach n wt:setnames (wt:setenv n (cdr (assoc n (cdr (assoc (car s) wt:setenvs))))))
  (setvar "DIMZIN" (caddr s))
  (setq *dyl:prep (strcat wt:in "\\Prep-" (cadddr s) ".csv"))
  (wt:sec (strcat "set in " name))
  (foreach n wt:setnames (wt:put (wt:line (list "env" n (getenv n)))))
  (eval (list 'defun 'wt:sethid (if hide (cons '/ hide)) '(wt:setin) '(wt:setread)))
  (wt:sethid)
)

;;  What the window has, the groups hidden (the checks of each one, as Dyl:SetHave makes
;;  them):
(defun wt:setin ()
  (foreach g wt:sethave
    (wt:put (wt:line (list "have" (car g) (vl-every '(lambda (f) (or (wcmatch (vl-symbol-name f) "`**") (eval f))) (cdr g)))))
  )
)

;;  The values read (an error stops the witness: "set stopped"):
(defun wt:setread (/ st:defs st:dso st:aph st:ado st:prp st:cfg st:bkg st:dpo st:svo st:pfp st:rea st:syn st:gaps st:aup
                   st:lkm st:alk st:csu st:lng st:rvo st:ssr st:stp st:act st:cvu
                  )
  (Dyl:SetRead)
)

;;  Settings.txt: what this AutoCAD gives (the lists of the choices, the git clone, the profile,
;;  the product key), the files of PrepSuite.csv read (MAJ:PrepRead, MAJ:PrepWinVals), then
;;  each state of wt:setstates:
(defun wt:settings (/ saved *dyl:prep err)
  (setq saved (mapcar 'getenv wt:setnames))
  (wt:sec "set lists")
  (foreach l (list (cons "units" (mapcar 'wt:two *ds:units*)) (cons "grids" (mapcar 'wt:two *ds:grids*)) (cons "cvlength" *dyl:cvlength*)
                   (cons "cvarea" *dyl:cvarea*) (cons "cvprec" *dyl:cvprec*) (cons "langs" *dyl:langs*)
                   (cons "fplangs" *fp:langs*) (cons "steps" MAJ:steps) (cons "groups" MAJ:groups)
                   (cons "setdefs" *dyl:setdefs*) (cons "setprefs" (list *dyl:setprefs*))
                   (cons "setdisplay" (mapcar '(lambda (d) (list (car d) (vl-symbol-name (cadr d)))) *dyl:setdisplay*))
                   (cons "fpprefs" (mapcar '(lambda (p) (list (car p) (cadr p))) *fp:prefs*))
                   (cons "lookwas" (mapcar '(lambda (p) (list (car p) (cdr p))) *ec:lookwas*))
             )
    (foreach r (cdr l) (wt:put (wt:line (cons (car l) r))))
  )
  (foreach p *fp:prefs*
    (foreach c (caddr p) (wt:put (wt:line (list "fpchoice" (car p) (car c) (cadr c)))))
  )
  (foreach ctx '(interface model layout tabs)
    (wt:put (wt:line (cons "names" (cons (vl-symbol-name ctx) (if Remote>>Dyl:DisplayNames (Remote>>Dyl:DisplayNames ctx))))))
  )
  (wt:sec "set inputs")
  (wt:put (wt:line (list "git" (Dyl:InfoGit-p))))
  (wt:put (wt:line (list "profile" (vla-get-ActiveProfile (vla-get-Profiles *acad:pref)))))
  (wt:put (wt:line (list "productkey" (vlax-product-key))))
  (foreach p wt:setpreps
    (setq *dyl:prep (strcat wt:in "\\Prep-" p ".csv"))
    (wt:rows (strcat "set prep " p) (MAJ:PrepRead))
    (wt:sec (strcat "set prepvals " p))
    (foreach v (MAJ:PrepWinVals (MAJ:PrepRead)) (wt:val v))
  )
  (setq err (vl-catch-all-apply '(lambda () (foreach s wt:setstates (wt:setstate s)))))
  ;;  The user settings given back as they were, whatever happened:
  (mapcar 'wt:setenv wt:setnames saved)
  (setvar "DIMZIN" wt:dimzin)
  (if (vl-catch-all-error-p err) (wt:sec (strcat "set stopped " (vl-catch-all-error-message err))))
  (wt:write (strcat wt:outdir "\\Settings.txt"))
)

;;-------------------------=={ Reactors }==------------------------;;

;;  The inputs of Reactors.txt, files of In (never a folder: each folder is a case): the names
;;  of In\Layers.csv, In\Types.csv and In\Commands.csv, the rows of In\Wcmatch.csv (a text
;;  and a pattern), and each In\LayerKeys-*.csv, ObjectLayerKeys-*.csv, Phase-*.csv and
;;  DrawOrder-*.csv read as the file of its kind ("missing": no file); with them the texts of
;;  wt:ints read by atoi, the phases codes and colours of wt:acis:
(setq wt:ints  '("99999999999" "-99999999999" "2147483647" "2147483648" "-2147483648" " +7x" "0x1A" "12abc" "  -0012"
                 "1000" "999" "05" "+0"
                )
      wt:acis  '(0 1 5 7 10 25 99 200 205 249 255)
      wt:froms '(nil "E" "D" "N")
      wt:bases '("A-DETL-THIN" "A-WALL-FULL" "A-ANNO")
      wt:langs '("en" "fr" "es")
)

;;  The first column of In\<name>.csv:
(defun wt:incol (name) (mapcar 'car (Remote>>Dyl:CsvReadLisp (strcat wt:in "\\" name ".csv") 1)))

;;  The names of the files In\<pre>-*.csv (what follows "<pre>-"), sorted, then "missing":
(defun wt:infiles (pre)
  (append (vl-sort (mapcar '(lambda (f) (substr (vl-filename-base f) (+ 2 (strlen pre))))
                           (vl-directory-files wt:in (strcat pre "-*.csv") 1)
                   )
                   '<
          )
          '("missing")
  )
)

;;  The keys rec as the drawing has them (Remote>>Dyl:LayerKeyInDrawing) while auto-phase is
;;  auto and the active phase pha, both given for a moment (locals of a function made for it):
(defun wt:lkin (auto pha recs)
  (eval (list 'defun 'wt:lkst '(/ Remote>>Dyl:PhaseAuto-p Remote>>Dyl:PhaseGet)
              (list 'defun 'Remote>>Dyl:PhaseAuto-p nil auto)
              (list 'defun 'Remote>>Dyl:PhaseGet nil pha)
              (list 'mapcar ''Remote>>Dyl:LayerKeyInDrawing (list 'quote recs))
        )
  )
  (wt:lkst)
)

;;  The phases of the file In\Phase-<name>.csv in the language lang (Dyl:LangAcad given for
;;  a moment), read where Remote>>Dyl:PhaseList reads it (*dyl:dylres pointed at a copy):
(defun wt:phlist (name lang / dir)
  (setq dir (strcat wt:work "\\phase-" name))
  (if (not (vl-file-directory-p (strcat dir "\\AEC\\Standard")))
    (progn
      (Dyl:UserMkdir (strcat dir "\\AEC\\Standard"))
      (if (findfile (strcat wt:in "\\Phase-" name ".csv"))
        (vl-file-copy (strcat wt:in "\\Phase-" name ".csv") (strcat dir "\\AEC\\Standard\\Phase.csv"))
      )
    )
  )
  (eval (list 'defun 'wt:phst '(/ Dyl:LangAcad *dyl:dylres)
              (list 'setq '*dyl:dylres dir)
              (list 'defun 'Dyl:LangAcad nil lang)
              '(Remote>>Dyl:PhaseList)
        )
  )
  (wt:phst)
)

;;  Reactors.txt: what the reactors (Auto layer keys, Auto-phase, Auto draw order) read and
;;  make of it: the lists of the code, wcmatch, atoi and snvalid, the layer keys read and
;;  what each gives in the drawing, the keys of the kinds of objects, the phases, the rules of
;;  the draw order and the level they give:
(defun wt:reactors (/ *lk:file* *lk:readcache* *olk:file* lays typs cmds keys rules wt:r)
  (setq lays (wt:incol "Layers")
        typs (wt:incol "Types")
        cmds (wt:incol "Commands")
  )
  (wt:sec "rx lists")
  (foreach r *ph:defaults* (wt:put (wt:line (cons "phdefault" r))))
  (foreach r (list (list "phnever" *ph:never*) (list "phskip" *ph:skip*) (list "olkskip" *olk:skip*)
                   (list "olkskipall" (Remote>>Dyl:ObjectKeysSkip)) (list "doskip" *do:skip*) (list "dorefresh" *do:refresh*)
                   (cons "lkweights" *lk:weights*) (cons "lkremoved" *lk:removed*) (cons "lkheader" *lk:header*)
                   (cons "olkheader" *olk:header*)
             )
    (wt:put (wt:line r))
  )
  (foreach r *lk:defaults* (wt:put (wt:line (cons "lkdefault" r))))
  (foreach r *olk:objects* (wt:put (wt:line (cons "olkobject" r))))
  (foreach r *do:defaults* (wt:put (wt:line (cons "dodefault" r))))
  (wt:put (wt:line (list "extnames" (getvar "EXTNAMES"))))
  (wt:sec "rx wcmatch")
  (foreach r (Remote>>Dyl:CsvReadLisp (strcat wt:in "\\Wcmatch.csv") 2)
    (setq wt:r (vl-catch-all-apply 'wcmatch r))
    (wt:put (wt:line (list (car r) (cadr r) (if (vl-catch-all-error-p wt:r) "ERR" wt:r))))
  )
  (wt:sec "rx atoi")
  (foreach s (append wt:nums wt:ints) (wt:put (wt:line (list s (itoa (atoi s))))))
  (wt:sec "rx snvalid")
  (foreach s (append lays wt:names) (wt:put (wt:line (list s (snvalid s)))))
  (wt:sec "lk weight")
  (foreach s (append wt:nums *lk:weights*) (wt:put (wt:line (list s (Remote>>Dyl:LayerKeyWeight s)))))
  (foreach n (wt:infiles "LayerKeys")
    (setq *lk:file*      (strcat wt:in "\\LayerKeys-" n ".csv")
          *lk:readcache* nil
          keys           (Remote>>Dyl:LayerKeyRead)
    )
    (wt:rows (strcat "lk read " n) keys)
    (wt:sec (strcat "lk lw " n))
    (foreach r keys (wt:put (wt:line (list (car r) (itoa (Remote>>Dyl:LayerKeyLw r))))))
    (wt:sec (strcat "lk indrawing " n))
    (foreach auto '(nil T)
      (foreach pha '(nil "E" "N" "D")
        (foreach r (wt:lkin auto pha keys) (wt:put (wt:line (cons (wt:cell auto) (cons (wt:cell pha) r)))))
      )
    )
    (wt:sec (strcat "lk layer " n))
    (foreach l (append lays (mapcar 'cadr keys))
      (wt:put (wt:line (cons l (cons (Remote>>Dyl:LayerKeyKeepColor l) (Remote>>Dyl:LayerKeyOfLayer l)))))
    )
    (wt:rows (strcat "lk phased " n) (list (Remote>>Dyl:LayerKeyPhased)))
  )
  (foreach n (wt:infiles "ObjectLayerKeys")
    (setq *olk:file* (strcat wt:in "\\ObjectLayerKeys-" n ".csv"))
    (wt:rows (strcat "olk read " n) (Remote>>Dyl:ObjectKeysRead))
  )
  (wt:sec "olk kind")
  (foreach typ typs
    (foreach cmd cmds (wt:put (wt:line (list typ cmd (car (Remote>>Dyl:ObjectKeysKind typ cmd))))))
  )
  (foreach n (wt:infiles "Phase")
    (foreach lang wt:langs (wt:rows (strcat "ph list " n " " lang) (wt:phlist n lang)))
  )
  (wt:sec "ph of")
  (foreach l lays
    (wt:put (wt:line (list l (Remote>>Dyl:PhaseOf l *ph:defaults*) (Remote>>Dyl:PhaseBase l *ph:defaults*))))
  )
  (wt:sec "ph target")
  (foreach l lays
    (foreach c '("E" "N" "D")
      (wt:put (wt:line (list l c (Remote>>Dyl:PhaseTarget l c *ph:defaults* wt:bases))))
    )
  )
  (wt:sec "ph color")
  (foreach a wt:acis
    (foreach f wt:froms
      (foreach to wt:froms (wt:put (wt:line (list (itoa a) f to (itoa (Remote>>Dyl:PhaseColor a f to))))))
    )
  )
  (wt:sec "do orderp")
  (foreach s (append wt:nums wt:ints) (wt:put (wt:line (list s (Remote>>Dyl:DrawOrderOrder-p s)))))
  (foreach n (wt:infiles "DrawOrder")
    (setq rules (if (= n "missing")
                  *do:defaults*
                  (Remote>>Dyl:DrawOrderParse (Remote>>Dyl:CsvReadLisp (strcat wt:in "\\DrawOrder-" n ".csv") 6))
                )
    )
    (wt:rows (strcat "do parse " n) rules)
    (wt:sec (strcat "do rule " n))
    (foreach l lays
      (foreach typ typs
        (wt:put (wt:line (list l typ (itoa (Remote>>Dyl:DrawOrderOf (list (cons 0 typ) (cons 8 l)) rules))
                               (car (Remote>>Dyl:DrawOrderRule (strcase l) typ rules))
                         )
                )
        )
      )
    )
  )
  (wt:write (strcat wt:outdir "\\Reactors.txt"))
)

;;  The case name: its folder copied to the work folder, the Lisp pointed at it, everything
;;  read, then written, in this order:
(defun wt:case (name / root)
  (setq root    (strcat wt:work "\\" name)
        wt:root root
        wt:out  nil
        wt:reads nil
  )
  (wt:copy (strcat wt:in "\\" name) root)
  (Dyl:UserMkdir (strcat root "\\Contents\\Modules\\Dynalisp\\Res"))
  (Dyl:UserMkdir (strcat root "\\Contents\\Resources"))
  (setq *dyl:contents   (strcat root "\\Contents")
        *dyl:user       (strcat root "\\User")
        *dyl:dylres     (strcat root "\\Contents\\Modules\\Dynalisp\\Res")
        *dyl:res        (strcat root "\\Contents\\Resources")
        *dyl:alias      (strcat root "\\Contents\\Resources\\Aliases.csv")
        *pst:readcache* nil
        *grp:cache*     nil
  )
  (wt:put (strcat "#case" (chr 31) name))
  (foreach key wt:keys (wt:preset key))
  (wt:groups)
  (wt:aliases)
  (wt:assemblies)
  (wt:materials)
  (wt:shows)
  (wt:qstab)
  (wt:qdtab)
  (foreach key wt:keys
    (wt:put (strcat "#" key " write" (chr 31) (wt:cell (Remote>>Dyl:PresetWrite key (cdr (assoc key wt:reads))))))
  )
  (wt:put (strcat "#groups write" (chr 31) (wt:cell (Remote>>Dyl:GroupsWriteOf (Remote>>Dyl:GroupsOf nil) nil))))
  (wt:put (strcat "#groups material write" (chr 31) (wt:cell (Remote>>Dyl:GroupsWriteOf (Remote>>Dyl:GroupsOf "Material") "Material"))))
  (wt:put (strcat "#aliases write" (chr 31) (wt:cell (Dyl:AliasWrite wt:als))))
  (Dyl:UserMkdir (strcat wt:outdir "\\" name))
  (if (vl-file-directory-p (strcat root "\\User"))
    (wt:copy (strcat root "\\User") (strcat wt:outdir "\\" name "\\User"))
  )
  (wt:write (strcat wt:outdir "\\" name "\\Witness.txt"))
)

;;  Every case, and the probes:
(defun wt:all (core)
  (Dyl:UserMkdir wt:outdir)
  (setq wt:names (mapcar 'car (Remote>>Dyl:CsvReadLisp (strcat wt:in "\\Probes.csv") 1)))
  (wt:info core)
  (wt:probes)
  (wt:settings)
  (wt:reactors)
  (foreach c (vl-sort (vl-remove-if '(lambda (d) (member d '("." ".."))) (vl-directory-files wt:in nil -1)) '<)
    (wt:case c)
  )
)

;;  The file f put on the clipboard of Windows as a file (PowerShell, Set-Clipboard -Path), to
;;  paste it where it goes (Ctrl+V in the conversation with Claude):
(defun wt:clip (f / sh)
  (if (setq sh (vlax-create-object "WScript.Shell"))
    (progn
      (vl-catch-all-apply
        'vlax-invoke-method
        (list sh 'Run (strcat "powershell -NoProfile -STA -Command \"Set-Clipboard -Path '" f "'\"") 0 :vlax-true)
      )
      (vlax-release-object sh)
    )
  )
)

;;  The witness folder zipped beside it (PowerShell). Returns the zip, nil when not made:
(defun wt:zip (/ sh zip)
  (setq zip (strcat wt:outdir ".zip"))
  (if (setq sh (vlax-create-object "WScript.Shell"))
    (progn
      (vl-catch-all-apply
        'vlax-invoke-method
        (list sh 'Run
              (strcat "powershell -NoProfile -Command \"Compress-Archive -Path '" wt:outdir "\\*' -DestinationPath '" zip "' -Force\"")
              0
              :vlax-true
        )
      )
      (vlax-release-object sh)
    )
  )
  (if (findfile zip) zip)
)

(defun wt:run (/ saved err zip)
  (vl-load-com)
  (setq wt:in     (strcat *dyl:repo "\\Installer\\Core\\Tests\\Witness\\In")
        wt:outdir (strcat (getenv "TEMP") "\\DynALisp Witness " (menucmd "M=$(edtime,$(getvar,date),YYYYMODD-HHMMSS)"))
        wt:work   (strcat wt:outdir " work")
        saved     (list *dyl:contents *dyl:user *dyl:dylres *dyl:res *dyl:alias Dyl:Data Dyl:DataHead Dyl:AsmDefs Dyl:AsmRead
                        Dyl:HatchDefs Dyl:MatDefs Dyl:MatBoth Dyl:AsmPats Dyl:AsmShows
                  )
        wt:dimzin (getvar "DIMZIN")
  )
  ;;  (the assemblies are read by Quick Draw, loaded before the folders are pointed at a case;
  ;;  never while it is turned off in the Startup Suite:)
  (if (and (not Dyl:QuickDrawAsmFix) (Dyl:SuiteFileOn-p (Remote>>Dyl:PresetProp "QuickDraw" 'path)))
    (Dyl:SuiteFileLoad (Remote>>Dyl:PresetProp "QuickDraw" 'path))
  )
  ;;  (Quick Shape the same, for its presets, section qstab:)
  (if (and (not Dyl:QuickShapeRead) (Dyl:SuiteFileOn-p (Remote>>Dyl:PresetProp "QuickShape" 'path)))
    (Dyl:SuiteFileLoad (Remote>>Dyl:PresetProp "QuickShape" 'path))
  )
  (cond
    ((not (vl-file-directory-p wt:in))
     (princ (strcat "\nWitness: no folder " wt:in " (only a git clone of DynALisp has it)."))
    )
    ((not Dyl:QuickDrawAsmFix)
     (princ "\nWitness: Quick Draw is turned off in the Startup Suite (Dyl-Suite): turn it on, the assemblies are read through it.")
    )
    (T
      (setq Dyl:Data      nil
            Dyl:DataHead  nil
            Dyl:AsmDefs   nil
            Dyl:AsmRead   nil
            Dyl:HatchDefs nil
            Dyl:MatDefs   nil
            Dyl:MatBoth   nil
            Dyl:AsmPats   nil
            Dyl:AsmShows  nil
            err           (vl-catch-all-apply 'wt:all (list (if (nth 5 saved) T)))
      )
      ;;  The folders and functions of DynALisp given back, the reads of the cases dropped:
      (setvar "DIMZIN" wt:dimzin)
      (setq *dyl:contents   (nth 0 saved)
            *dyl:user       (nth 1 saved)
            *dyl:dylres     (nth 2 saved)
            *dyl:res        (nth 3 saved)
            *dyl:alias      (nth 4 saved)
            Dyl:Data        (nth 5 saved)
            Dyl:DataHead    (nth 6 saved)
            Dyl:AsmDefs     (nth 7 saved)
            Dyl:AsmRead     (nth 8 saved)
            Dyl:HatchDefs   (nth 9 saved)
            Dyl:MatDefs     (nth 10 saved)
            Dyl:MatBoth     (nth 11 saved)
            Dyl:AsmPats     (nth 12 saved)
            Dyl:AsmShows    (nth 13 saved)
            *mt:patunits*   nil
            *pst:readcache* nil
            *grp:cache*     nil
            *mt:oldstamp*   nil
            *qd:asmdefs*    nil
            *qd:asmcache*   nil
            *mt:defcache*   nil
            *hp:defcache*   nil
            wt:reads        nil
            wt:als          nil
      )
      ;;  (the default presets of Quick Shape made again on the files of DynALisp:)
      (if (and Dyl:QuickShapeDefault *qs:defrows*) (setq *qs:defaults* (mapcar 'Dyl:QuickShapeDefault *qs:defrows*)))
      ;;  (and those of Quick Draw, what it keeps of the assemblies dropped:)
      (if (and Dyl:QuickDrawDefault *qd:defrows*) (setq *qd:defaults* (mapcar 'Dyl:QuickDrawDefault *qd:defrows*)))
      (wt:qdfresh)
      (cond
        ((vl-catch-all-error-p err)
         ;;  The lines of the case it stopped in, written all the same, so the section it
         ;;  stopped in is known:
         (if wt:out
           (progn
             (wt:put (strcat "#stopped" (chr 31) (vl-catch-all-error-message err)))
             (wt:write (strcat wt:outdir "\\Stopped " (vl-filename-base (cond (wt:root) ("case"))) ".txt"))
           )
         )
         (princ (strcat "\nWitness: stopped, " (vl-catch-all-error-message err) ". What was written is in " wt:outdir "."))
        )
        ((setq zip (wt:zip))
         (wt:clip zip)
         (princ (strcat "\nWitness: written to " zip ", and put on the clipboard: paste it (Ctrl+V)."))
        )
        ((princ (strcat "\nWitness: written to " wt:outdir " (not zipped)."))
         (startapp "explorer" (strcat "\"" wt:outdir "\""))
        )
      )
    )
  )
  (princ)
)

(wt:run)
