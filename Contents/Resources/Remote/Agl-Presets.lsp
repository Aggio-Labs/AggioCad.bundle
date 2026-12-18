;; Agl-Presets - The presets of the preset tools (Quick Draw...): read, written, run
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
;;  Apps\Draw\Agl-QuickDraw.lsp) keeps its presets in a CSV file of the Dynalisp Res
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
;;  tool (see Agl:DynList in AggioCad.mnl): defined when the main command is turned on,
;;  listed under it in Agl-Suite and run by the aliases given to it there.
;;
;;  A tool adds its spec to *agl:presetspecs* from a Remote file, so the commands of its
;;  custom presets exist before its App is loaded (see Remote\Agl-QuickDrawPresets.lsp):
;;
;;    ("QuickDraw"                                      ; key of the tool
;;     (file . "QuickDraw.csv")                         ; presets file, in the Dynalisp Res folder
;;     (header "Id" "Group" "Name" ...)                 ; columns of the presets file
;;     (default . "QD-*")                               ; wcmatch of the default ids (upper case)
;;     (blank3 . T)                                     ; the column 3 may be empty (the pattern
;;                                                      ; of a hatch preset: None, Void)
;;     (head . 4)                                       ; a user copy is read only when its header
;;                                                      ; begins with these 4 names (see
;;                                                      ; Remote>>Agl:PresetFile)
;;     (base . "Pst-QuickDraw")                         ; command prefix of the default presets
;;     (cmd . "Pst-QuickDrawCustom")                    ; command prefix of the custom presets
;;     (title . "Quick Draw")                           ; name of the tool
;;     (path . "AggioCad\\Apps\\Draw\\Agl-QuickDraw.lsp") ; App, its path in the Startup Suite
;;     (info . 3)                                       ; column shown in a custom command description
;;     (desc . "draws an outline and fills it with its hatch.")
;;     (get . Agl:QuickDrawGet)                         ; App function: id -> preset
;;     (run . Agl:QuickDrawRun)                         ; App function: draws a preset
;;    )


;;-------------------------=={ Presets }==------------------------;;

;;;  Value of the property prop of the spec of the tool key:
(defun Remote>>Agl:PresetProp (key prop)
  (cdr (assoc prop (cdr (assoc key *agl:presetspecs*))))
)

;;;  Default presets file of the tool key:
(defun Remote>>Agl:PresetDefault (key)
  (strcat *agl:res "\\" (Remote>>Agl:PresetProp key 'file))
)

;;;  Presets file of the tool key to read: the user copy when there is one, else the default
;;;  (see Agl:UserFile in AggioCad.mnl). With (head . n) in its spec, a user copy whose header
;;;  does not begin with the first n names of the header of the tool (any case) is another file
;;;  of the same name (of an older version): the default is read in its place:
(defun Remote>>Agl:PresetFile (key / def fle n)
  (setq def (Remote>>Agl:PresetDefault key)
        fle (Agl:UserFile def)
  )
  (if (and (/= (strcase fle) (strcase def))
           (setq n (Remote>>Agl:PresetProp key 'head))
           (not (equal (mapcar 'strcase (Agl:LM:sublst (Agl:CsvHead fle) 0 n))
                       (mapcar 'strcase (Agl:LM:sublst (Remote>>Agl:PresetProp key 'header) 0 n))
                )
           )
      )
    def
    fle
  )
)

;;;  Presets file of the tool key to write: the user copy:
(defun Remote>>Agl:PresetFileW (key)
  (Agl:UserFileW (Remote>>Agl:PresetDefault key))
)

;;;  Rows of the presets file of the tool key (as many columns as its header):
(defun Remote>>Agl:PresetCsv (key)
  (Agl:CsvRead (Remote>>Agl:PresetFile key) (length (Remote>>Agl:PresetProp key 'header)))
)

;;;  Name -> its letters and digits in CamelCase ("Modular brick 2" -> "ModularBrick2"):
(defun Remote>>Agl:PresetCamel (nam / up out)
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

;;;  Give the presets of lst without id ("") a custom id made from their name,
;;;  unique in lst (cu-Test, cu-Test2...):
(defun Remote>>Agl:PresetIds (lst / ids base id i)
  (setq ids (mapcar '(lambda (r) (strcase (car r))) lst))
  (mapcar
    '(lambda (r)
       (if (= "" (car r))
         (progn
           (setq base (strcat "cu-" (cond ((/= "" (setq id (Remote>>Agl:PresetCamel (nth 2 r)))) id) ("Preset")))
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

;;;  Clean the rows read from the presets file of the tool key. defs are the default
;;;  presets of the App (nil when the App is not loaded: the default ids are then told
;;;  apart by their prefix). Any other id that is not a custom id (cu-...), or a repeated
;;;  custom id, is cleared; rows without name or column 3 (unless the tool says it may be
;;;  empty, blank3) and repeated default ids are dropped; then the presets without id get one:
(defun Remote>>Agl:PresetClean (key rows defs / lst)
  (foreach row rows
    (cond
      ((if defs
         (assoc (car row) defs)
         (wcmatch (strcase (car row)) (Remote>>Agl:PresetProp key 'default))
       )
      )
      ((and (wcmatch (strcase (car row)) "CU-?*") (not (assoc (car row) lst))))
      ((setq row (cons "" (cdr row))))
    )
    (if
      (and (/= "" (nth 2 row))
           (or (/= "" (nth 3 row)) (Remote>>Agl:PresetProp key 'blank3))
           (or (= "" (car row)) (not (assoc (car row) lst)))
      )
      (setq lst (cons row lst))
    )
  )
  (Remote>>Agl:PresetIds (reverse lst))
)

;;;  Read the presets of the tool key with the default presets defs of its App. Each row
;;;  goes through the App function fix (values in upper case...), then the rows are
;;;  cleaned (see above) and the default presets missing from the file are added with
;;;  their default values. A read is kept (*pst:readcache*: ((key stamp . presets) ...)) and
;;;  given again while none of the data files it depends on changed (see
;;;  Remote>>Agl:PresetStamps) and with the same fix and the same number of defaults: the 860
;;;  assemblies of the building code, read and cleaned again each time a preset window or a
;;;  tab of the Manager opened, took seconds:
(defun Remote>>Agl:PresetRead (key defs fix / stm hit lst miss)
  (setq stm (list (Remote>>Agl:PresetStamps) fix (length defs))
        hit (assoc key *pst:readcache*)
  )
  (if (and hit (equal stm (cadr hit)))
    (cddr hit)
    (progn
      (if (not (setq lst (Remote>>Agl:PresetReadCore key defs fix)))
        (progn
          (setq lst (Remote>>Agl:PresetClean key (mapcar fix (Remote>>Agl:PresetCsv key)) defs))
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

;;;  The same read by AggioCad.Core when it is loaded, the same rows (checked by the witness
;;;  files): the assemblies of Quick Draw read with their own fix and defaults (Agl:AsmRead, in
;;;  millimetres as they are written: the factor 1.0). nil for any other read, or when the Lisp
;;;  reads them (see Installer\Core\Data\Assemblies.cs). The 860 assemblies fixed and cleaned in
;;;  Lisp took a second in each drawing the Assembly Presets tab opened in:
(defun Remote>>Agl:PresetReadCore (key defs fix)
  (if (and (= "QuickDrawAssembly" key)
           (eq 'Agl:QuickDrawAsmFix fix)
           Agl:AsmRead
           Agl:QuickDrawAsmDefs
           (equal defs (Agl:QuickDrawAsmDefs))
      )
    (Agl:AsmRead *agl:contents 1.0 (getvar "DIMZIN"))
  )
)

;;;  The date and size of every data file a read of presets depends on: the presets of every
;;;  tool (the fix of Quick Draw reads the materials, that of the materials the hatch presets)
;;;  and the groups (a row gets the case of its group). The user copy of each, else the
;;;  default. Read again when one of them changes, in DynALisp or out of it (Excel):
(defun Remote>>Agl:PresetStamps ()
  (mapcar '(lambda (f) (list f (vl-file-systime f) (vl-file-size f)))
          (append (mapcar '(lambda (s) (Agl:UserFile (Remote>>Agl:PresetDefault (car s)))) *agl:presetspecs*)
                  (mapcar '(lambda (k) (Agl:UserFile (Remote>>Agl:GroupsFileOf (car k)))) *grp:kinds*)
          )
  )
)

;;  The presets read (Remote>>Agl:PresetRead), read again when DynALisp loads:
(setq *pst:readcache* nil)

;;;  What is made from the data files the same way in every drawing and is slow to make (the
;;;  860 assemblies read and fixed, what Quick Draw shows of them) is kept for the whole session
;;;  on the blackboard, under name: (key . value). f is applied to args only when what it is
;;;  made from differs from the key kept: key (what the caller adds: the units of the drawing...)
;;;  with Remote>>Agl:SessionStamps. A drawing opened after the first one gets it without making
;;;  it. vl-bb-ref gives a copy of what it holds, so the keys are kept apart
;;;  (*agl:sessionkeys*: ((name . key) ...)), and the value is copied only when its key is the
;;;  one asked. Each part is timed in the Manager (Pst-DiagnosticsAggioCad):
(defun Remote>>Agl:SessionKept (name key f args / keys v)
  (setq key  (cons (Remote>>Agl:SessionStamps) key)
        keys (vl-bb-ref '*agl:sessionkeys*)
  )
  (if (and (assoc name keys) (equal key (cdr (assoc name keys))))
    (Remote>>Agl:ManagerTimed (strcat "Kept for the session, copied (" (vl-symbol-name name) ")") 'vl-bb-ref (list name))
    (progn
      (setq v (Remote>>Agl:ManagerTimed (strcat "Kept for the session, made (" (vl-symbol-name name) ")") f args))
      (vl-bb-set name v)
      (vl-bb-set '*agl:sessionkeys* (cons (cons name key) (vl-remove (assoc name keys) keys)))
      v
    )
  )
)

;;;  What every drawing reads alike: the date and size of every presets file and groups file
;;;  (Remote>>Agl:PresetStamps: the presets, the assemblies, the materials, the hatch presets),
;;;  the count of the data files written by DynALisp in the session (*agl:datawrites*, see
;;;  Agl:CsvWrite: a file written twice in the same second at the same size), and the
;;;  date of the defaults of the presets (read with a user copy: the default assemblies) and of
;;;  the files of the code that makes what is kept (both changed by a git pull in the session):
(defun Remote>>Agl:SessionStamps ()
  (list (Remote>>Agl:PresetStamps)
        (vl-bb-ref '*agl:datawrites*)
        (mapcar '(lambda (s) (vl-file-systime (Remote>>Agl:PresetDefault (car s)))) *agl:presetspecs*)
        (mapcar '(lambda (f) (vl-file-systime (strcat *agl:resources f)))
                '("\\Apps\\Draw\\Agl-QuickDraw.lsp" "\\Remote\\Agl-Materials.lsp" "\\Remote\\Agl-Presets.lsp" "\\Remote\\Agl-Groups.lsp")
        )
  )
)

;;;  Write the presets file of the tool key, the new custom presets getting their id
;;;  first. Returns T on success (nil if the file is open in Excel). The reads kept are
;;;  dropped, even when the date of the file did not change (written in the same second):
(defun Remote>>Agl:PresetWrite (key lst)
  (setq *pst:readcache* nil)
  (Agl:CsvWrite (cons (Remote>>Agl:PresetProp key 'header) (Remote>>Agl:PresetIds lst))
                        (Remote>>Agl:PresetFileW key)
  )
)

;;;  Preset id of the tool key, with the values edited by the user (defs and fix: see
;;;  Remote>>Agl:PresetRead):
(defun Remote>>Agl:PresetGet (key defs fix id)
  (cond
    ((assoc id (Remote>>Agl:PresetRead key defs fix)))
    ((assoc id defs))
  )
)

;;-------------------------=={ Custom preset commands }==------------------------;;

;;;  Command of a custom preset id of the tool key: "cu-Test" -> "Pst-QuickDrawCustomTest"
(defun Remote>>Agl:PresetCmd (key id)
  (strcat (Remote>>Agl:PresetProp key 'cmd) (substr id 4))
)

;;;  Command of the preset id of the tool key, default or custom (nil for a custom preset
;;;  without id yet, or a tool without commands): "qd-Brick" -> "Pst-QuickDrawBrick",
;;;  "cu-Test" -> "Pst-QuickDrawCustomTest"
(defun Remote>>Agl:PresetCommand (key id)
  (cond
    ((or (= "" id) (not (Remote>>Agl:PresetProp key 'cmd))) nil)
    ((wcmatch (strcase id) "CU-*") (Remote>>Agl:PresetCmd key id))
    ((strcat (Remote>>Agl:PresetProp key 'base) (substr id 4)))
  )
)

;;;  The custom presets of every tool (with commands) as dynamic children of its main command:
;;;  ((COMMAND NAME DESCRIPTION PATH BODY) ...), see Agl:DynList in AggioCad.mnl.
(defun Remote>>Agl:PresetChildren (/ key res)
  (foreach spec *agl:presetspecs*
    (setq key (car spec))
    (foreach r (if (Remote>>Agl:PresetProp key 'cmd) (Remote>>Agl:PresetClean key (Remote>>Agl:PresetCsv key) nil))
      (if (wcmatch (strcase (car r)) "CU-*")
        (setq res (cons (list (strcase (Remote>>Agl:PresetCmd key (car r)))
                              (strcat (Remote>>Agl:PresetProp key 'title) " " (nth 2 r))
                              (strcat "Custom preset ("
                                      (nth 1 r)
                                      ", "
                                      (strcase (nth (Remote>>Agl:PresetProp key 'info) r))
                                      "): "
                                      (Remote>>Agl:PresetProp key 'desc)
                              )
                              (Remote>>Agl:PresetProp key 'path)
                              (list 'Remote>>Agl:PresetCustomRun key (car r))
                        )
                        res
                  )
        )
      )
    )
  )
  (reverse res)
)

;;;  Run the custom preset id of the tool key, loading its App first if needed:
(defun Remote>>Agl:PresetCustomRun (key id / path run rec)
  (setq path (Remote>>Agl:PresetProp key 'path)
        run  (Remote>>Agl:PresetProp key 'run)
  )
  (if (not (eval run)) (load (Agl:ModPath path) nil))
  (cond
    ((not (eval run)) (princ (strcat "\n--> Unable to load " (vl-filename-base path) ".lsp")))
    ((and (setq rec (apply (Remote>>Agl:PresetProp key 'get) (list id))) (= id (car rec)))
     (apply run (list rec))
    )
    ((princ (strcat "\nThis custom preset no longer exists: see " (vl-filename-base path) ".")))
  )
  (princ)
)

;;  Register the provider of the custom preset commands (once):
(if (not (member 'Remote>>Agl:PresetChildren *agl:dynproviders*))
  (setq *agl:dynproviders* (cons 'Remote>>Agl:PresetChildren *agl:dynproviders*))
)

;;-------------------------=={ Window }==------------------------;;

;;  The window of a preset tool is in .NET: each tab of the Manager (Remote\Agl-Manager.lsp)
;;  is shown by a function of AggioCad.Windows.dll (Agl:QuickDrawWindow, Agl:AsmWindow,
;;  Agl:ShapeWindow, Agl:MatWindow, Agl:HatchWindow; Installer\Windows\PresetTabs.cs), its
;;  values made, read back, checked and saved by AggioCad.Core.dll
;;  (Installer\Core\Data\PresetTab.cs), with no Lisp in between. The Lisp preset engine it
;;  replaced (Remote>>Dyl:PresetDialog, its DCL dialog and its WPF window) was removed once
;;  the witness of each window confirmed the plugin gives the same values; git keeps its code.
;;  What the Lisp alone knows is given to the window by the App:

;;;  The names an alias cannot take: ((NAME what-has-it) ...), the Lisp commands defined
;;;  (not the aliases of DynALisp: they are aliases) and the aliases of acad.pgp. The
;;;  commands of AutoCAD are checked once the window is closed (getcname, status -4 of the
;;;  window):
(defun Remote>>Agl:PresetCmdsTaken (/ defs res v)
  (setq defs (mapcar 'strcase *agl:aliasdefs*))
  (foreach a (atoms-family 1)
    (if (and (wcmatch (strcase a) "C:?*")
             (not (member (substr (strcase a) 3) defs))
             (not (vl-catch-all-error-p (setq v (vl-catch-all-apply 'eval (list (read a))))))
             v
        )
      (setq res (cons (list (substr (strcase a) 3) "a command") res))
    )
  )
  (foreach p (if Agl:PgpAliases (Agl:PgpAliases))
    (setq res (cons (list (car p) (strcat "an alias of acad.pgp (" (cdr p) ")")) res))
  )
  res
)
