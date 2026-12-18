;; Display Wheel - Quick display choices in a ring at the cursor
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

;;  The ring is shown by AggioCad.Windows.dll (Installer\Windows\Wheel.cs): its segments,
;;  set in Agl-Settings > Display > Display wheel, are menus or values of Scaled lineweights
;;  and Display colors, the active phase, Auto-phase and the Lineweight monitor; a segment
;;  picked runs (Agl:WheelDo what value) of AggioCad.mnl at the command line. Its shortcut
;;  (a key or a button of the mouse) is caught by the plugin itself, without this command.

;;-------------------------=={ Commands }==------------------------;;

;;; Display Wheel
;;; Shows a ring of display choices at the cursor: Scaled lineweights, Display colors, the active phase and Auto-phase, picked with one click.
(defun c:Agl-DisplayWheel ()
  (cond
    ((not Agl:DisplayWheel)
     (princ "\nDisplay wheel: AggioCad.Windows.dll is not loaded, run Agl-Diagnostics.")
    )
    ((not (Agl:DisplayWheel))
     (princ "\nDisplay wheel: open a drawing first.")
    )
  )
  (princ)
)
