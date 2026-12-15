;; Agl-SysVars - Dynalisp system variable profiles: preferred values set in every drawing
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

;;  Loaded at startup with the other Remote files, before the Apps.
;;
;;  System variable profiles: one CSV file each in Modules\Dynalisp\Res\SysVars
;;  (Default.csv...), named by the file. Saved profiles go to the user copy of that folder
;;  (User\Modules\Dynalisp\Res\SysVars, see Agl:UserDirW in AggioCad.mnl). One system
;;  variable per row, its preferred value as text:
;;    Variable;Value
;;    PICKADD;2
;;  A value is read as the type of the current value of its variable: a whole number, a
;;  real, a text, or a point written "x,y" or "x,y,z". The protected variables
;;  (Res\SysVarsProtected.csv, see Remote>>Agl:SysVarKeep) get their preferred value in
;;  every drawing whatever the profile, and no profile changes them.
;;
;;  While System variables is on (Overrides in Agl-Settings, DynalispSysVarOn user setting,
;;  off by default), each drawing opened gets the preferred values of the active profile
;;  (DynalispSysVarProfile, chosen in Agl-SysVars), see Remote>>Agl:SysVarApply. Every
;;  change saved stamps DynalispSysVarStamp, so the drawings already open apply it when they
;;  are made current (Agl:SetSync in AggioCad.mnl, while Settings sync is on).
;;
;;  Use in an App:
;;    (Remote>>Agl:SysVarProfile)      -> name of the active profile ("Default"), nil if none
;;    (Remote>>Agl:SysVarRead "Default") -> rows of a profile: (("PICKADD" "2") ...)
;;    (Remote>>Agl:SysVarApply)        -> applies the active profile, returns a status line

(vl-load-com)

(setq *sv:header* '("Variable" "Value"))

;;-------------------------=={ Profiles }==------------------------;;

;;;  Default folder of the profiles:
(defun Remote>>Agl:SysVarDefaultDir ()
  (strcat *agl:res "\\SysVars")
)

;;;  Folder of the profiles: the user copy once the profiles were saved, else the default
;;;  folder (see Agl:UserDir in AggioCad.mnl):
(defun Remote>>Agl:SysVarDir ()
  (Agl:UserDir (Remote>>Agl:SysVarDefaultDir))
)

;;;  Folder where the profiles are saved: the user copy, made from the default profiles the
;;;  first time:
(defun Remote>>Agl:SysVarDirW ()
  (Agl:UserDirW (Remote>>Agl:SysVarDefaultDir))
)

;;;  CSV file of the profile name:
(defun Remote>>Agl:SysVarFile (name)
  (strcat (Remote>>Agl:SysVarDir) "\\" name ".csv")
)

;;;  Names of the profiles (their file names), sorted:
(defun Remote>>Agl:SysVarProfiles ()
  (acad_strlsort (mapcar 'vl-filename-base (vl-directory-files (Remote>>Agl:SysVarDir) "*.csv" 1)))
)

;;;  Active profile: the one chosen when its file exists, else Default, else the first one
;;;  (nil: there is none):
(defun Remote>>Agl:SysVarProfile (/ p)
  (cond
    ((and (setq p (getenv "DynalispSysVarProfile")) (/= "" p) (findfile (Remote>>Agl:SysVarFile p))) p)
    ((findfile (Remote>>Agl:SysVarFile "Default")) "Default")
    ((car (Remote>>Agl:SysVarProfiles)))
  )
)

;;;  Make name the active profile:
(defun Remote>>Agl:SysVarProfileSet (name)
  (setenv "DynalispSysVarProfile" (cond (name) ("")))
)

;;;  Rows of the profile name: (("VARIABLE" "value") ...) in file order, the names in upper
;;;  case, the empty or repeated names skipped:
(defun Remote>>Agl:SysVarRead (name / fle var lst)
  (if (and name Agl:CsvRead (findfile (setq fle (Remote>>Agl:SysVarFile name))))
    (foreach r (Agl:CsvRead fle 2)
      (if (and (/= "" (setq var (strcase (car r)))) (not (assoc var lst)))
        (setq lst (cons (list var (cadr r)) lst))
      )
    )
  )
  (reverse lst)
)

;;-------------------------=={ Protected variables }==------------------------;;

;;  The protected variables: their preferred value is set in every drawing whatever the
;;  active profile, and no profile changes them. Variable;Value rows of
;;  Modules\Dynalisp\Res\SysVarsProtected.csv (its user copy once saved, see Agl:UserFile in
;;  AggioCad.mnl), outside the profiles folder so it is not a profile. An empty value: the
;;  variable is protected only (no profile changes it, it is not set).

;;;  Default file of the protected variables:
(defun Remote>>Agl:SysVarKeepFile ()
  (strcat *agl:res "\\SysVarsProtected.csv")
)

;;;  Rows of the protected variables: (("VARIABLE" "value") ...), sorted by name:
(defun Remote>>Agl:SysVarKeep (/ var lst)
  (if Agl:CsvRead
    (foreach r (Agl:CsvRead (Agl:UserFile (Remote>>Agl:SysVarKeepFile)) 2)
      (if (and (/= "" (setq var (strcase (car r)))) (not (assoc var lst))) (setq lst (cons (list var (cadr r)) lst)))
    )
  )
  (vl-sort lst '(lambda (a b) (< (car a) (car b))))
)

;;;  Save rows ((variable value) ...) as the protected variables. T on success, nil when the
;;;  file cannot be written:
(defun Remote>>Agl:SysVarKeepWrite (rows)
  (Agl:CsvWrite (cons *sv:header* rows) (Agl:UserFileW (Remote>>Agl:SysVarKeepFile)))
)

;;-------------------------=={ Values }==------------------------;;

;;;  Value of the text str for the system variable var, of the type of its current value.
;;;  nil when var is not a system variable or str is not a valid value for it:
(defun Remote>>Agl:SysVarValue (var str / cur v)
  (setq cur (getvar var)
        str (vl-string-trim " " str)
  )
  (cond
    ((= 'STR (type cur)) str)
    ((= 'INT (type cur))
     (if (and (setq v (distof str 2)) (equal v (fix v) 1e-9)) (fix v))
    )
    ((= 'REAL (type cur)) (distof str 2))
    ((= 'LIST (type cur))
     (setq v (vl-catch-all-apply 'read (list (strcat "(" (vl-string-translate "," " " str) ")"))))
     (if (and (listp v) (= (length v) (length cur)) (vl-every 'numberp v)) (mapcar 'float v))
    )
  )
)

;;;  Text of a value: a whole number, a real without its trailing zeros, a text, a point
;;;  "x,y" or "x,y,z" (nil: ""):
(defun Remote>>Agl:SysVarText (val / s)
  (cond
    ((= 'STR (type val)) val)
    ((= 'INT (type val)) (itoa val))
    ((= 'REAL (type val))
     (setq s (rtos val 2 6))
     (if (vl-string-search "." s) (vl-string-right-trim "." (vl-string-right-trim "0" s)) s)
    )
    ((= 'LIST (type val)) (Agl:LM:lst->str (mapcar 'Remote>>Agl:SysVarText val) ","))
    ("")
  )
)

;;;  T when the system variable var already has the value val (texts in any case):
(defun Remote>>Agl:SysVarSame-p (var val / cur)
  (setq cur (getvar var))
  (if (= 'STR (type cur)) (= (strcase cur) (strcase val)) (equal cur val 1e-6))
)

;;;  T when the system variable var can be set (not read-only): its own value set back:
(defun Remote>>Agl:SysVarWritable-p (var)
  (not (vl-catch-all-error-p (vl-catch-all-apply 'setvar (list var (getvar var)))))
)

;;;  Set the system variables of rows ((var text) ...) that differ from their preferred
;;;  value, but the protected ones (keep: their names). Returns (set failed): the names
;;;  set, the names that could not be (unknown variable, value not valid, read-only):
(defun Remote>>Agl:SysVarSet (rows keep / val done bad)
  (foreach r rows
    (cond
      ((member (car r) keep))
      ((not (setq val (Remote>>Agl:SysVarValue (car r) (cadr r)))) (setq bad (cons (car r) bad)))
      ((Remote>>Agl:SysVarSame-p (car r) val))
      ((vl-catch-all-error-p (vl-catch-all-apply 'setvar (list (car r) val))) (setq bad (cons (car r) bad)))
      ((setq done (cons (car r) done)))
    )
  )
  (list (reverse done) (reverse bad))
)

;;;  Set the protected variables keep ((var text) ...: those with a value) and the rows of a
;;;  profile (its protected variables skipped). Returns (set failed) as Remote>>Agl:SysVarSet:
(defun Remote>>Agl:SysVarSetAll (rows keep / a b)
  (setq a (Remote>>Agl:SysVarSet (vl-remove-if '(lambda (r) (= "" (cadr r))) keep) nil)
        b (Remote>>Agl:SysVarSet rows (mapcar 'car keep))
  )
  (list (append (car a) (car b)) (append (cadr a) (cadr b)))
)

;;-------------------------=={ Override }==------------------------;;

;;;  T when the preferred values are set in every drawing (System variables in Agl-Settings,
;;;  DynalispSysVarOn user setting, off by default):
(defun Remote>>Agl:SysVarOn-p ()
  (= "1" (getenv "DynalispSysVarOn"))
)

;;;  Turn the override on or off (the drawings already open follow, see the stamp):
(defun Remote>>Agl:SysVarOnSet (on)
  (setenv "DynalispSysVarOn" (if on "1" "0"))
  (Remote>>Agl:SysVarStampSet)
)

;;;  Stamp of the last change saved (override, active profile or its values): a drawing
;;;  already open applies the profile again when it changed (see Agl:SetSync):
(defun Remote>>Agl:SysVarStamp () (getenv "DynalispSysVarStamp"))

;;;  Stamp a change now (CDATE), so the drawings already open apply the profile again.
(defun Remote>>Agl:SysVarStampSet () (setenv "DynalispSysVarStamp" (rtos (getvar "CDATE") 2 8)))

;;;  Set the preferred values of the active profile in the current drawing while the
;;;  override is on. The drawing is not marked as modified by it. Returns a status line:
(defun Remote>>Agl:SysVarApply (/ pro res)
  (cond
    ((not (Remote>>Agl:SysVarOn-p)) "off (see Agl-Settings)")
    (T
     (setq pro (Remote>>Agl:SysVarProfile))
     (if acad-push-dbmod (acad-push-dbmod))
     (setq res (Remote>>Agl:SysVarSetAll (Remote>>Agl:SysVarRead pro) (Remote>>Agl:SysVarKeep)))
     (if acad-pop-dbmod (acad-pop-dbmod))
     (strcat (cond (pro) ("no profile"))
             ": "
             (if (car res)
               (strcat (itoa (length (car res))) " set (" (Agl:LM:lst->str (car res) ", ") ")")
               "every variable already set"
             )
             (if (cadr res) (strcat ", not set: " (Agl:LM:lst->str (cadr res) ", ")) "")
     )
    )
  )
)

(princ)
