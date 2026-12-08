;; Dyl-Presets - The presets of the preset tools (Quick Draw...): read, written, run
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

;;  Loaded at startup with the other Remote files. A preset tool (e.g. Quick Draw,
;;  Apps\Draw\Dyl-QuickDraw.lsp) keeps its presets in a CSV file of the Dynalisp Res
;;  folder: they are read, written and run as commands here, and edited in its tab of the
;;  Manager, in .NET (see Window below).
;;
;;  A preset is a list of strings (id group name ...): the first three columns are the
;;  same for every tool, the next ones are the values of the tool. id is the id of a
;;  default preset (defined by the App, e.g. "qd-Demo"), or a custom id "cu-<Name>"
;;  (e.g. cu-ModularBrick) given the first time a custom preset is read or saved:
;;  renaming the preset keeps its id. The command of a default preset is <base><Id>
;;  (e.g. qd-Brick -> Pst-QuickDrawBrick, defined in the App). Each custom preset has a command <cmd><Name>
;;  (e.g. Pst-QuickDrawCustomModularBrick), a dynamic child of the main command of the
;;  tool (see Dyl:DynList in dynalisp.mnl): defined when the main command is turned on,
;;  listed under it in Dyl-Suite and run by the aliases given to it there.
;;
;;  A tool adds its spec to *dyl:presetspecs* from a Remote file, so the commands of its
;;  custom presets exist before its App is loaded (see Remote\Dyl-QuickDrawPresets.lsp):
;;
;;    ("QuickDraw"                                      ; key of the tool
;;     (file . "QuickDraw.csv")                         ; presets file, in the Dynalisp Res folder
;;     (header "Id" "Group" "Name" ...)                 ; columns of the presets file
;;     (default . "QD-*")                               ; wcmatch of the default ids (upper case)
;;     (blank3 . T)                                     ; the column 3 may be empty (the pattern
;;                                                      ; of a hatch preset: None, Void)
;;     (head . 4)                                       ; a user copy is read only when its header
;;                                                      ; begins with these 4 names (see
;;                                                      ; Remote>>Dyl:PresetFile)
;;     (base . "Pst-QuickDraw")                         ; command prefix of the default presets
;;     (cmd . "Pst-QuickDrawCustom")                    ; command prefix of the custom presets
;;     (title . "Quick Draw")                           ; name of the tool
;;     (path . "Dynalisp\\Apps\\Draw\\Dyl-QuickDraw.lsp") ; App, relative to the Modules folder
;;     (info . 3)                                       ; column shown in a custom command description
;;     (desc . "draws an outline and fills it with its hatch.")
;;     (get . Dyl:QuickDrawGet)                         ; App function: id -> preset
;;     (run . Dyl:QuickDrawRun)                         ; App function: draws a preset
;;    )


;;-------------------------=={ Presets }==------------------------;;

;;  Value of the property prop of the spec of the tool key:
(defun Remote>>Dyl:PresetProp (key prop)
  (cdr (assoc prop (cdr (assoc key *dyl:presetspecs*))))
)

;;  Default presets file of the tool key:
(defun Remote>>Dyl:PresetDefault (key)
  (strcat (if *dyl:dylres *dyl:dylres (strcat *dyl:dyl "\\Res")) "\\" (Remote>>Dyl:PresetProp key 'file))
)

;;  Presets file of the tool key to read: the user copy when there is one, else the default
;;  (see Dyl:UserFile in dynalisp.mnl). With (head . n) in its spec, a user copy whose header
;;  does not begin with the first n names of the header of the tool (any case) is another file
;;  of the same name (of an older version): the default is read in its place:
(defun Remote>>Dyl:PresetFile (key / def fle n)
  (setq def (Remote>>Dyl:PresetDefault key)
        fle (Dyl:UserFile def)
  )
  (if (and (/= (strcase fle) (strcase def))
           (setq n (Remote>>Dyl:PresetProp key 'head))
           (not (equal (mapcar 'strcase (Remote>>LM:sublst (Remote>>Dyl:CsvHead fle) 0 n))
                       (mapcar 'strcase (Remote>>LM:sublst (Remote>>Dyl:PresetProp key 'header) 0 n))
                )
           )
      )
    def
    fle
  )
)

;;  Presets file of the tool key to write: the user copy:
(defun Remote>>Dyl:PresetFileW (key)
  (Dyl:UserFileW (Remote>>Dyl:PresetDefault key))
)

;;  Rows of the presets file of the tool key (as many columns as its header):
(defun Remote>>Dyl:PresetCsv (key)
  (Remote>>Dyl:CsvRead (Remote>>Dyl:PresetFile key) (length (Remote>>Dyl:PresetProp key 'header)))
)

;;  Name -> its letters and digits in CamelCase ("Modular brick 2" -> "ModularBrick2"):
(defun Remote>>Dyl:PresetCamel (nam / up out)
  (setq up  T
        out ""
  )
  (foreach c (vl-string->list nam)
    (if (or (< 47 c 58) (< 64 c 91) (< 96 c 123))
      (setq out (strcat out (chr (if (and up (< 96 c 123)) (- c 32) c)))
            up  nil
      )
      (setq up T)
    )
  )
  out
)

;;  Give the presets of lst without id ("") a custom id made from their name,
;;  unique in lst (cu-Test, cu-Test2...):
(defun Remote>>Dyl:PresetIds (lst / ids base id i)
  (setq ids (mapcar '(lambda (r) (strcase (car r))) lst))
  (mapcar
    '(lambda (r)
       (if (= "" (car r))
         (progn
           (setq base (strcat "cu-" (cond ((/= "" (setq id (Remote>>Dyl:PresetCamel (nth 2 r)))) id) ("Preset")))
                 id   base
                 i    1
           )
           (while (member (strcase id) ids) (setq id (strcat base (itoa (setq i (1+ i))))))
           (setq ids (cons (strcase id) ids))
           (cons id (cdr r))
         )
         r
       )
     )
    lst
  )
)

;;  Clean the rows read from the presets file of the tool key. defs are the default
;;  presets of the App (nil when the App is not loaded: the default ids are then told
;;  apart by their prefix). Any other id that is not a custom id (cu-...), or a repeated
;;  custom id, is cleared; rows without name or column 3 (unless the tool says it may be
;;  empty, blank3) and repeated default ids are dropped; then the presets without id get one:
(defun Remote>>Dyl:PresetClean (key rows defs / lst)
  (foreach row rows
    (cond
      ((if defs
         (assoc (car row) defs)
         (wcmatch (strcase (car row)) (Remote>>Dyl:PresetProp key 'default))
       )
      )
      ((and (wcmatch (strcase (car row)) "CU-?*") (not (assoc (car row) lst))))
      ((setq row (cons "" (cdr row))))
    )
    (if
      (and (/= "" (nth 2 row))
           (or (/= "" (nth 3 row)) (Remote>>Dyl:PresetProp key 'blank3))
           (or (= "" (car row)) (not (assoc (car row) lst)))
      )
      (setq lst (cons row lst))
    )
  )
  (Remote>>Dyl:PresetIds (reverse lst))
)

;;  Read the presets of the tool key with the default presets defs of its App. Each row
;;  goes through the App function fix (values in upper case...), then the rows are
;;  cleaned (see above) and the default presets missing from the file are added with
;;  their default values. A read is kept (*pst:readcache*: ((key stamp . presets) ...)) and
;;  given again while none of the data files it depends on changed (see
;;  Remote>>Dyl:PresetStamps) and with the same fix and the same number of defaults: the 860
;;  assemblies of the building code, read and cleaned again each time a preset window or a
;;  tab of the Manager opened, took seconds:
(defun Remote>>Dyl:PresetRead (key defs fix / stm hit lst miss)
  (setq stm (list (Remote>>Dyl:PresetStamps) fix (length defs))
        hit (assoc key *pst:readcache*)
  )
  (if (and hit (equal stm (cadr hit)))
    (cddr hit)
    (progn
      (if (not (setq lst (Remote>>Dyl:PresetReadCore key defs fix)))
        (progn
          (setq lst (Remote>>Dyl:PresetClean key (mapcar fix (Remote>>Dyl:PresetCsv key)) defs))
          (foreach x defs
            (if (not (assoc (car x) lst)) (setq miss (cons x miss)))
          )
          (setq lst (append lst (reverse miss)))
        )
      )
      (setq *pst:readcache* (cons (cons key (cons stm lst)) (vl-remove hit *pst:readcache*)))
      lst
    )
  )
)

;;  The same read by DynALisp.Core when it is loaded, the same rows (checked by the witness
;;  files): the assemblies of Quick Draw read with their own fix and defaults (Dyl:AsmRead, in
;;  millimetres as they are written: the factor 1.0). nil for any other read, or when the Lisp
;;  reads them (see Installer\Core\Data\Assemblies.cs). The 860 assemblies fixed and cleaned in
;;  Lisp took a second in each drawing the Assembly Presets tab opened in:
(defun Remote>>Dyl:PresetReadCore (key defs fix)
  (if (and (= "QuickDrawAssembly" key)
           (eq 'Dyl:QuickDrawAsmFix fix)
           Dyl:AsmRead
           Dyl:QuickDrawAsmDefs
           (equal defs (Dyl:QuickDrawAsmDefs))
      )
    (Dyl:AsmRead *dyl:contents 1.0 (getvar "DIMZIN"))
  )
)

;;  The date and size of every data file a read of presets depends on: the presets of every
;;  tool (the fix of Quick Draw reads the materials, that of the materials the hatch presets)
;;  and the groups (a row gets the case of its group). The user copy of each, else the
;;  default. Read again when one of them changes, in DynALisp or out of it (Excel):
(defun Remote>>Dyl:PresetStamps ()
  (mapcar '(lambda (f) (list f (vl-file-systime f) (vl-file-size f)))
          (append (mapcar '(lambda (s) (Dyl:UserFile (Remote>>Dyl:PresetDefault (car s)))) *dyl:presetspecs*)
                  (mapcar '(lambda (k) (Dyl:UserFile (Remote>>Dyl:GroupsFileOf (car k)))) *grp:kinds*)
          )
  )
)

;;  The presets read (Remote>>Dyl:PresetRead), read again when DynALisp loads:
(setq *pst:readcache* nil)

;;  What is made from the data files the same way in every drawing and is slow to make (the
;;  860 assemblies read and fixed, what Quick Draw shows of them) is kept for the whole session
;;  on the blackboard, under name: (key . value). f is applied to args only when what it is
;;  made from differs from the key kept: key (what the caller adds: the units of the drawing...)
;;  with Remote>>Dyl:SessionStamps. A drawing opened after the first one gets it without making
;;  it. vl-bb-ref gives a copy of what it holds, so the keys are kept apart
;;  (*dyl:sessionkeys*: ((name . key) ...)), and the value is copied only when its key is the
;;  one asked. Each part is timed in the Manager (Pst-DiagnosticsDynalisp):
(defun Remote>>Dyl:SessionKept (name key f args / keys v)
  (setq key  (cons (Remote>>Dyl:SessionStamps) key)
        keys (vl-bb-ref '*dyl:sessionkeys*)
  )
  (if (and (assoc name keys) (equal key (cdr (assoc name keys))))
    (Remote>>Dyl:ManagerTimed (strcat "Kept for the session, copied (" (vl-symbol-name name) ")") 'vl-bb-ref (list name))
    (progn
      (setq v (Remote>>Dyl:ManagerTimed (strcat "Kept for the session, made (" (vl-symbol-name name) ")") f args))
      (vl-bb-set name v)
      (vl-bb-set '*dyl:sessionkeys* (cons (cons name key) (vl-remove (assoc name keys) keys)))
      v
    )
  )
)

;;  What every drawing reads alike: the date and size of every presets file and groups file
;;  (Remote>>Dyl:PresetStamps: the presets, the assemblies, the materials, the hatch presets),
;;  the count of the data files written by DynALisp in the session (*dyl:datawrites*, see
;;  Remote>>Dyl:CsvWrite: a file written twice in the same second at the same size), and the
;;  date of the defaults of the presets (read with a user copy: the default assemblies) and of
;;  the files of the code that makes what is kept (both changed by a git pull in the session):
(defun Remote>>Dyl:SessionStamps ()
  (list (Remote>>Dyl:PresetStamps)
        (vl-bb-ref '*dyl:datawrites*)
        (mapcar '(lambda (s) (vl-file-systime (Remote>>Dyl:PresetDefault (car s)))) *dyl:presetspecs*)
        (mapcar '(lambda (f) (vl-file-systime (strcat *dyl:dyl f)))
                '("\\Apps\\Draw\\Dyl-QuickDraw.lsp" "\\Remote\\Dyl-Materials.lsp" "\\Remote\\Dyl-Presets.lsp" "\\Remote\\Dyl-Groups.lsp")
        )
  )
)

;;  Write the presets file of the tool key, the new custom presets getting their id
;;  first. Returns T on success (nil if the file is open in Excel). The reads kept are
;;  dropped, even when the date of the file did not change (written in the same second):
(defun Remote>>Dyl:PresetWrite (key lst)
  (setq *pst:readcache* nil)
  (Remote>>Dyl:CsvWrite (cons (Remote>>Dyl:PresetProp key 'header) (Remote>>Dyl:PresetIds lst))
                        (Remote>>Dyl:PresetFileW key)
  )
)

;;  Preset id of the tool key, with the values edited by the user (defs and fix: see
;;  Remote>>Dyl:PresetRead):
(defun Remote>>Dyl:PresetGet (key defs fix id)
  (cond
    ((assoc id (Remote>>Dyl:PresetRead key defs fix)))
    ((assoc id defs))
  )
)

;;-------------------------=={ Custom preset commands }==------------------------;;

;;  Command of a custom preset id of the tool key: "cu-Test" -> "Pst-QuickDrawCustomTest"
(defun Remote>>Dyl:PresetCmd (key id)
  (strcat (Remote>>Dyl:PresetProp key 'cmd) (substr id 4))
)

;;  Command of the preset id of the tool key, default or custom (nil for a custom preset
;;  without id yet, or a tool without commands): "qd-Brick" -> "Pst-QuickDrawBrick",
;;  "cu-Test" -> "Pst-QuickDrawCustomTest"
(defun Remote>>Dyl:PresetCommand (key id)
  (cond
    ((or (= "" id) (not (Remote>>Dyl:PresetProp key 'cmd))) nil)
    ((wcmatch (strcase id) "CU-*") (Remote>>Dyl:PresetCmd key id))
    ((strcat (Remote>>Dyl:PresetProp key 'base) (substr id 4)))
  )
)

;;  The custom presets of every tool (with commands) as dynamic children of its main command:
;;  ((COMMAND NAME DESCRIPTION PATH BODY) ...), see Dyl:DynList in dynalisp.mnl.
(defun Remote>>Dyl:PresetChildren (/ key res)
  (foreach spec *dyl:presetspecs*
    (setq key (car spec))
    (foreach r (if (Remote>>Dyl:PresetProp key 'cmd) (Remote>>Dyl:PresetClean key (Remote>>Dyl:PresetCsv key) nil))
      (if (wcmatch (strcase (car r)) "CU-*")
        (setq res (cons (list (strcase (Remote>>Dyl:PresetCmd key (car r)))
                              (strcat (Remote>>Dyl:PresetProp key 'title) " " (nth 2 r))
                              (strcat "Custom preset ("
                                      (nth 1 r)
                                      ", "
                                      (strcase (nth (Remote>>Dyl:PresetProp key 'info) r))
                                      "): "
                                      (Remote>>Dyl:PresetProp key 'desc)
                              )
                              (Remote>>Dyl:PresetProp key 'path)
                              (list 'Remote>>Dyl:PresetCustomRun key (car r))
                        )
                        res
                  )
        )
      )
    )
  )
  (reverse res)
)

;;  Run the custom preset id of the tool key, loading its App first if needed:
(defun Remote>>Dyl:PresetCustomRun (key id / path run rec)
  (setq path (Remote>>Dyl:PresetProp key 'path)
        run  (Remote>>Dyl:PresetProp key 'run)
  )
  (if (not (eval run)) (load (strcat *dyl:module "\\" path) nil))
  (cond
    ((not (eval run)) (princ (strcat "\n--> Unable to load " (vl-filename-base path) ".lsp")))
    ((and (setq rec (apply (Remote>>Dyl:PresetProp key 'get) (list id))) (= id (car rec)))
     (apply run (list rec))
    )
    ((princ (strcat "\nThis custom preset no longer exists: see " (vl-filename-base path) ".")))
  )
  (princ)
)

;;  Register the provider of the custom preset commands (once):
(if (not (member 'Remote>>Dyl:PresetChildren *dyl:dynproviders*))
  (setq *dyl:dynproviders* (cons 'Remote>>Dyl:PresetChildren *dyl:dynproviders*))
)

;;-------------------------=={ Window }==------------------------;;

;;  The window of a preset tool is in .NET: each tab of the Manager (Remote\Dyl-Manager.lsp)
;;  is shown by a function of DynALisp.Windows.dll (Dyl:QuickDrawWindow, Dyl:AsmWindow,
;;  Dyl:ShapeWindow, Dyl:MatWindow, Dyl:HatchWindow; Installer\Windows\PresetTabs.cs), its
;;  values made, read back, checked and saved by DynALisp.Core.dll
;;  (Installer\Core\Data\PresetTab.cs), with no Lisp in between. The Lisp preset engine it
;;  replaced (Remote>>Dyl:PresetDialog, its DCL dialog and its WPF window) was removed once
;;  the witness of each window confirmed the plugin gives the same values; git keeps its code.
;;  What the Lisp alone knows is given to the window by the App:

;;  The names an alias cannot take: ((NAME what-has-it) ...), the Lisp commands defined
;;  (not the aliases of DynALisp: they are aliases) and the aliases of acad.pgp. The
;;  commands of AutoCAD are checked once the window is closed (getcname, status -4 of the
;;  window):
(defun Remote>>Dyl:PresetCmdsTaken (/ defs res v)
  (setq defs (mapcar 'strcase *dyl:aliasdefs*))
  (foreach a (atoms-family 1)
    (if (and (wcmatch (strcase a) "C:?*")
             (not (member (substr (strcase a) 3) defs))
             (not (vl-catch-all-error-p (setq v (vl-catch-all-apply 'eval (list (read a))))))
             v
        )
      (setq res (cons (list (substr (strcase a) 3) "a command") res))
    )
  )
  (foreach p (if Dyl:PgpAliases (Dyl:PgpAliases))
    (setq res (cons (list (car p) (strcat "an alias of acad.pgp (" (cdr p) ")")) res))
  )
  res
)
