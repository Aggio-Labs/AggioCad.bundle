;; Groups - The groups of the presets and of the materials, and the Preset Groups window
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

;;  Two lists of groups, each one a file of one group per row (header "Group"; the user's
;;  copy under User, see Agl:UserFile), its kind k:
;;
;;    nil         the groups of the presets (Res\Groups.csv): by the kind of drawing they are
;;                used in (Quick Draw, Quick Shape, the assemblies, the hatch presets)
;;    "Material"  the groups of the materials (Res\MaterialGroups.csv): by what they are made
;;                of (Masonry, Wood, Insulation...); the Group list of the Materials window,
;;                and the material Group list beside the Material list of a preset window
;;                and of a layer of an assembly
;;
;;  The Group list of every preset window lists the groups of its kind (those of the presets,
;;  or those of the materials in the Materials window), edited in the Preset Groups window opened by the open
;;  button beside it (Remote>>Agl:GroupsDialogOf). A group renamed there is renamed in the
;;  files of every preset tool of that kind ((groups . "Material") of its spec in
;;  *agl:presetspecs*, see Remote>>Agl:GroupsRenameOf). This file loads before
;;  Agl-Materials.lsp and Dyl-Paths.lsp (the readers of the presets files use it).
;;
;;    (Remote>>Agl:Groups)              -> the groups of the presets, in their order
;;    (Remote>>Agl:GroupsOf k)          -> the groups of the kind k, in their order
;;    (Remote>>Agl:GroupCase g)         -> g as written in the groups of the presets (any
;;                                         case), else g; Remote>>Agl:GroupCaseOf: of kind k
;;    (Remote>>Agl:GroupsDialogOf n k)  -> the Preset Groups window on the groups of kind k,
;;                                         n: presets using each group

;;  The groups of the presets when Groups.csv cannot be read: by the kind of drawing they are
;;  used in, the plans by their type:
(setq *grp:defaults* '("Floor" "Wall" "Ceiling" "Roof" "Finish" "Structural" "Site"
                       "Elevation" "Section" "Detail" "Annotation" "Phase" "Area" "Generic"
                      )
)

;;  The groups of the materials when MaterialGroups.csv cannot be read: by what they are made
;;  of, then the space of an assembly (Air: the air spaces, Void), the materials of the phases
;;  and the others:
(setq *grp:matdefaults* '("Concrete" "Masonry" "Metal" "Wood" "Board" "Insulation" "Finish"
                          "Roofing" "Site" "Air" "Phase" "Generic"
                         )
)

;;  The kinds of groups: (kind file defaults noun), noun what uses them in the Preset Groups
;;  window ("1 preset", "2 materials"):
(setq *grp:kinds* '((nil "Groups.csv" *grp:defaults* "preset")
                    ("Material" "MaterialGroups.csv" *grp:matdefaults* "material")
                   )
)

;;  The groups read, by kind (see Remote>>Agl:GroupsOf), read again when DynALisp loads:
(setq *grp:cache* nil)

;;;  The kind k of groups ((kind file defaults noun), the groups of the presets for any other k):
(defun Remote>>Agl:GroupsKind (k)
  (cond ((if k (assoc k *grp:kinds*))) ((assoc nil *grp:kinds*)))
)

;;;  The default groups file of the kind k (Res\Groups.csv or Res\MaterialGroups.csv under
;;;  Contents):
(defun Remote>>Agl:GroupsFileOf (k)
  (strcat *agl:res "\\" (cadr (Remote>>Agl:GroupsKind k)))
)

;;;  The groups of the file f: its rows, without the empty and repeated ones (any case), nil
;;;  when it has none:
(defun Remote>>Agl:GroupsRead (f / lst)
  (foreach r (if (and f (findfile f)) (Agl:CsvRead f 1))
    (if (and (/= "" (car r)) (not (member (strcase (car r)) (mapcar 'strcase lst))))
      (setq lst (cons (car r) lst))
    )
  )
  (reverse lst)
)

;;;  The groups of the kind k (the user's copy of its file, else the default one), read again
;;;  only when the file changed (*grp:cache*: ((kind (file date) . groups) ...)):
(defun Remote>>Agl:GroupsOf (k / d f c)
  (setq d (Remote>>Agl:GroupsKind k)
        f (Agl:UserFile (Remote>>Agl:GroupsFileOf (car d)))
        c (list f (if (findfile f) (vl-file-systime f)))
  )
  (if (not (equal c (cadr (assoc (car d) *grp:cache*))))
    (setq *grp:cache* (cons (cons (car d) (cons c (cond ((Remote>>Agl:GroupsRead f)) ((eval (caddr d))))))
                            (vl-remove (assoc (car d) *grp:cache*) *grp:cache*)
                      )
    )
  )
  (cddr (assoc (car d) *grp:cache*))
)

;;;  The groups of the presets:
(defun Remote>>Agl:Groups ()
  (Remote>>Agl:GroupsOf nil)
)

;;;  The default groups of the kind k (its file as shipped, never its user copy):
(defun Remote>>Agl:GroupsDefaultsOf (k)
  (cond ((Remote>>Agl:GroupsRead (Remote>>Agl:GroupsFileOf k))) ((eval (caddr (Remote>>Agl:GroupsKind k)))))
)

;;;  The group g as written in the groups of the kind k (any case: "section" -> "Section"),
;;;  else g itself (a group typed in a presets file that is not one of them is kept):
(defun Remote>>Agl:GroupCaseOf (g k)
  (cond
    ((vl-some '(lambda (x) (if (= (strcase x) (strcase g)) x)) (Remote>>Agl:GroupsOf k)))
    (g)
  )
)

;;;  The same, in the groups of the presets:
(defun Remote>>Agl:GroupCase (g)
  (Remote>>Agl:GroupCaseOf g nil)
)

;;;  Save the groups lst of the kind k (the user's copy of its file). Returns T, nil when it
;;;  cannot be written (open in Excel):
(defun Remote>>Agl:GroupsWriteOf (lst k)
  (if (Agl:CsvWrite (cons '("Group") (mapcar 'list lst)) (Agl:UserFileW (Remote>>Agl:GroupsFileOf k)))
    (progn (setq *grp:cache* nil *pst:readcache* nil) t)
  )
)

;;;  The group g once the renames pairs ((old . new) ...) are applied (any case):
(defun Remote>>Agl:GroupRenamed (g pairs / p)
  (if (setq p (vl-some '(lambda (x) (if (= (strcase (car x)) (strcase g)) x)) pairs)) (cdr p) g)
)

;;;  Rename the groups of the renames pairs ((old . new) ...) of the kind k in the files of
;;;  every preset tool of that kind (*agl:presetspecs*: its (groups . k), none for the groups
;;;  of the presets: Quick Draw, Quick Shape, the hatch presets...; "Material": the
;;;  materials), saved now: each file as it is on disk (the user's copy, else the default),
;;;  its other values kept. Returns the tools whose file could not be written:
(defun Remote>>Agl:GroupsRenameOf (pairs k / key rows new bad)
  (setq k               (car (Remote>>Agl:GroupsKind k))
        *pst:readcache* nil
  )
  ;;  A materials file of DynALisp 1.1 and older is split first (its user copy is not read as
  ;;  it is, see Remote>>Agl:PresetFile, and would be written over):
  (if Remote>>Agl:MaterialMigrate (Remote>>Agl:MaterialMigrate))
  (foreach spec *agl:presetspecs*
    (setq key  (car spec)
          rows (if (= k (car (Remote>>Agl:GroupsKind (cdr (assoc 'groups (cdr spec)))))) (Remote>>Agl:PresetCsv key))
          new  (mapcar '(lambda (r) (cons (car r) (cons (Remote>>Agl:GroupRenamed (nth 1 r) pairs) (cddr r)))) rows)
    )
    (if (and (not (equal rows new))
             (not (Agl:CsvWrite (cons (Remote>>Agl:PresetProp key 'header) new) (Remote>>Agl:PresetFileW key)))
        )
      (setq bad (cons (Remote>>Agl:PresetProp key 'title) bad))
    )
  )
  bad
)

;;-------------------------=={ Preset Groups window }==------------------------;;

;;  The Preset Groups window (Res\Agl-PresetGroups.xaml, shown by AggioCad.Windows.dll): its
;;  groups are a list of rows edited in the window itself (Installer\Windows\Engine\Rows.cs),
;;  a row per group: (name presets original), its name, how many presets use it (shown only)
;;  and its name in the file ("" for a group added), so that the groups renamed are renamed in
;;  the presets on OK. The window checks the names (not empty, without ; , or ", one of each).

;;;  The row of the group g of the window, its name in the file org ("": added), used: the
;;;  presets using each group (((GROUP . n) ...)), noun what they are ("preset", "material"):
(defun Remote>>Agl:GroupsRow (g org used noun / n)
  (setq n (cdr (assoc (strcase org) used)))
  (list g (cond ((not n) "") ((= 1 n) (strcat "1 " noun)) ((strcat (itoa n) " " noun "s"))) org)
)

;;;  The problem of the names of groups lst (nil: none): a name with ; , or " (the
;;;  separators of the CSV files), or given twice (any case):
(defun Remote>>Agl:GroupsCheck (lst / bad seen)
  (foreach g lst
    (cond
      (bad)
      ((vl-some '(lambda (c) (vl-string-search c g)) '(";" "," "\""))
       (setq bad (strcat "The group " g " cannot hold ; , or \"."))
      )
      ((member (strcase g) seen) (setq bad (strcat "The group " g " is given twice.")))
      ((setq seen (cons (strcase g) seen)))
    )
  )
  bad
)

;;;  The Preset Groups window on the groups of the kind k (titled Material Groups for the
;;;  groups of the materials): add, rename, remove and order the groups. used: the number of
;;;  presets in each group (((group . n) ...), any case, shown beside each group). OK saves the
;;;  groups (Groups.csv or MaterialGroups.csv) and renames the groups renamed in the files of
;;;  every preset tool of that kind (see Remote>>Agl:GroupsRenameOf). Returns the renames
;;;  ((old . new) ...) on OK (nil: none, or T), nil on Cancel; the caller renames them in the
;;;  presets it is editing:
(defun Remote>>Agl:GroupsDialogOf (used k / d org res rows lst pairs bad msg)
  (setq d    (Remote>>Agl:GroupsKind k)
        k    (car d)
        used (mapcar '(lambda (x) (cons (strcase (car x)) (cdr x))) used)
        org  (Remote>>Agl:GroupsOf k)
        rows (mapcar '(lambda (g) (Remote>>Agl:GroupsRow g g used (cadddr d))) org)
  )
  ;;  Shown again on the rows edited while a name is not valid (checked here too, the window
  ;;  checks them first):
  (while
    (progn
      (setq res  (Agl:WinShow
               "Agl-PresetGroups.xaml"
               (append
                 (list (cons "gl/rows" rows)
                       ;;  Reset: the default groups, those of the file keep their presets:
                       (cons "gl/defs"
                             (mapcar '(lambda (g) (Remote>>Agl:GroupsRow g (if (member g org) g "") used (cadddr d)))
                                     (Remote>>Agl:GroupsDefaultsOf k)
                             )
                       )
                       (list "gl/new" (list "New group" "" ""))
                 )
                 ;;  The groups of the materials: the window is titled so (win/title, see
                 ;;  Installer\Windows\Engine\Session.cs):
                 (if k (list (cons "win/title" "AggioCad - Material Groups")))
               )
             )
      )
      (if (= 1 (car res))
        (progn
          (setq rows (vl-remove-if '(lambda (x) (= "" (vl-string-trim " " (car x)))) (cdr (assoc "gl/rows" (cdr res))))
                lst  (mapcar '(lambda (x) (vl-string-trim " " (car x))) rows)
                msg  (Remote>>Agl:GroupsCheck lst)
          )
          (if msg (progn (alert msg) T))
        )
      )
    )
  )
  (if (= 1 (car res))
    (progn
      (cond
        ((not lst) (alert "Keep at least one group.") nil)
        ((Remote>>Agl:GroupsWriteOf lst k)
         (setq pairs (vl-remove-if '(lambda (x) (or (= "" (car x)) (= (car x) (cdr x))))
                                   (mapcar '(lambda (x) (cons (caddr x) (vl-string-trim " " (car x)))) rows)
                     )
         )
         (if (setq bad (Remote>>Agl:GroupsRenameOf pairs k))
           (alert (strcat "The groups could not be renamed in the presets of: "
                          (Agl:LM:lst->str bad ", ")
                          " (is the file open in Excel?)."
                  )
           )
         )
         (cond (pairs) (T))
        )
        (T (alert (strcat "The groups could not be saved: is " (cadr d) " open in Excel?")) nil)
      )
    )
  )
)
