;; Agl-CmdOptimizer - Prepares the drawing before the save and print commands and REGEN
;; Copyright (C) 2023  Samuel Martineau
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

;;  Output prep redefinitions: the native save commands (SAVE, QSAVE, SAVEAS, +SAVEAS),
;;  print commands (PLOT, PUBLISH, EXPORTPDF, EXPORTDWF, EXPORTDWFX), PREVIEW and REGEN are
;;  undefined at startup when the output prep is on in Agl-Settings and their command
;;  below is turned on in Agl-Suite (see Agl:Redefine in Resources\AggioCad.mnl), so
;;  they run these commands. Each one runs the prep steps checked for it in
;;  Agl-Settings (Agl:PrepFor, skipped when the output prep is off or not loaded),
;;  then the native command: the "_." prefix always calls it (even when undefined),
;;  and (initdia) forces its dialog box to be displayed.
;;  The commands of a group share its steps: the All saves column for the saves, All
;;  prints for the prints (*agl:prepgroups* and Agl:PrepCol). REGEN
;;  runs by default only the draw order (the active preset applied to the drawing,
;;  while auto draw order is on).
;;  Agl-CmdOptimizer turns the redefinition on or off, as the "Command optimizer"
;;  checkbox of Agl-Settings does (Agl:RedefineSet, for every drawing).

;;-------------------------=={ Commands }==------------------------;;

;;; Command Optimizer
;;; Turns the redefinition of the save and print commands and REGEN on or off, as in Agl-Settings.
(defun c:Agl-CmdOptimizer (/ cur new)
  (if (not Agl:RedefineSet)
    (princ "\n--> Output prep not loaded in this drawing (see the AggioCad startup log).")
    (progn
      (setq cur (Agl:Redefine-p))
      (princ (strcat "\n" (Agl:Status) "."))
      (initget "On Off")
      (setq new (getkword (strcat "\nCommand optimizer, for every drawing [On/Off] <" (if cur "Off" "On") ">: "))
            new (if new (= "On" new) (not cur))
      )
      (if (eq new cur)
        (princ (strcat "\nCommand optimizer already " (if cur "on" "off") "."))
        (Agl:RedefineSet new)
      )
    )
  )
  (princ)
)

;;; Save
;;; Runs the output prep steps checked for All saves in Agl-Settings, then the native SAVE dialog.
;;;  The steps of the output prep before the native command cmd, caught: a step that fails
;;;  is said, any command it left running is cancelled, and the native command runs all the
;;;  same, so a drawing is always saved and plotted (an error stopped the save):
(defun Agl:PrepSafe (cmd / res)
  (if (and Agl:PrepFor (vl-catch-all-error-p (setq res (vl-catch-all-apply 'Agl:PrepFor (list cmd)))))
    (progn
      (if (< 0 (logand 1 (getvar "CMDACTIVE"))) (vl-catch-all-apply 'command nil))
      (princ (strcat "\n--> Output prep before " cmd " failed (" (vl-catch-all-error-message res) "): " cmd " runs without it."))
    )
  )
)

(defun c:SAVE ()
  (Agl:PrepSafe "SAVE")
  (initdia)
  (vl-cmdf "_.SAVE")
  (princ)
)

;;; Quick Save
;;; Runs the output prep steps checked for All saves in Agl-Settings, then the native QSAVE.
(defun c:QSAVE ()
  (Agl:PrepSafe "QSAVE")
  ;; a drawing never saved: QSAVE shows the Save As dialog (no dialog is shown to a
  ;; command run by Lisp without initdia: it asked for the file name on the command line)
  (if (= 0 (getvar "DWGTITLED")) (initdia))
  (vl-cmdf "_.QSAVE")
  (princ)
)

;;; Save As
;;; Runs the output prep steps checked for All saves in Agl-Settings, then the native SAVEAS dialog.
(defun c:SAVEAS ()
  (Agl:PrepSafe "SAVEAS")
  (initdia)
  (vl-cmdf "_.SAVEAS")
  (princ)
)

;;; Save As Options
;;; Runs the output prep steps checked for All saves in Agl-Settings, then the native +SAVEAS (its prompts left to the user or menu macro).
(defun c:+SAVEAS ()
  (Agl:PrepSafe "+SAVEAS")
  (initdia)
  (vl-cmdf "_.+SAVEAS")
  (princ)
)

;;; Plot
;;; Runs the output prep steps checked for All prints in Agl-Settings, then the native PLOT dialog.
(defun c:PLOT ()
  (Agl:PrepSafe "PLOT")
  (initdia)
  (vl-cmdf "_.PLOT")
  (princ)
)

;;; Publish
;;; Runs the output prep steps checked for All prints in Agl-Settings, then the native PUBLISH dialog.
(defun c:PUBLISH ()
  (Agl:PrepSafe "PUBLISH")
  (initdia)
  (vl-cmdf "_.PUBLISH")
  (princ)
)

;;; Plot Preview
;;; Runs the output prep steps checked for PREVIEW in Agl-Settings, then the native PREVIEW.
(defun c:PREVIEW ()
  (Agl:PrepSafe "PREVIEW")
  (vl-cmdf "_.PREVIEW")
  (princ)
)

;;; Export PDF
;;; Runs the output prep steps checked for All prints in Agl-Settings, then the native EXPORTPDF dialog.
(defun c:EXPORTPDF ()
  (Agl:PrepSafe "EXPORTPDF")
  (initdia)
  (vl-cmdf "_.EXPORTPDF")
  (princ)
)

;;; Export DWF
;;; Runs the output prep steps checked for All prints in Agl-Settings, then the native EXPORTDWF dialog.
(defun c:EXPORTDWF ()
  (Agl:PrepSafe "EXPORTDWF")
  (initdia)
  (vl-cmdf "_.EXPORTDWF")
  (princ)
)

;;; Export DWFx
;;; Runs the output prep steps checked for All prints in Agl-Settings, then the native EXPORTDWFX dialog.
(defun c:EXPORTDWFX ()
  (Agl:PrepSafe "EXPORTDWFX")
  (initdia)
  (vl-cmdf "_.EXPORTDWFX")
  (princ)
)

;;; Regen
;;; Runs the output prep steps checked for REGEN in Agl-Settings (the draw order by default), then the native REGEN.
(defun c:REGEN ()
  (Agl:PrepSafe "REGEN")
  (vl-cmdf "_.REGEN")
  (princ)
)

(princ)
