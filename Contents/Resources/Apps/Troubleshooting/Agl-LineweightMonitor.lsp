;; Lineweight Monitor - The properties of the object under the cursor, as set and as shown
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

;;  The box beside the cursor is shown by AggioCad.Lineweights.dll (Monitor.cs and Box.cs of
;;  Installer\Lineweights),
;;  which reads, for the object under the cursor (in a block too), its layer, colour,
;;  linetype, lineweight, transparency and plot style as set and as resolved, the pen of the
;;  plot style table and the width Scaled lineweights shows it at, and asks
;;  AggioCad.DisplayColors.dll the colour it is shown in. It stays on for the session, until
;;  Escape or the command again.

;;-------------------------=={ Commands }==------------------------;;

;;; Lineweight Monitor
;;; Turns on or off a box beside the cursor with the object under it: its layer, color, linetype and lineweight as set and as shown, its pen and the width it is shown at.
(defun c:Agl-LineweightMonitor (/ r)
  (if Agl:LineweightMonitor
    (progn
      (setq r (vl-catch-all-apply 'Agl:LineweightMonitor '("Toggle")))
      (princ
        (cond
          ((vl-catch-all-error-p r)
           (strcat "\nLineweight monitor: " (vl-catch-all-error-message r)))
          ((= r "on")
           "\nLineweight monitor on: move the cursor over the objects to see their properties, their pen and the width they are shown at. Press Escape or run it again to turn it off.")
          ("\nLineweight monitor off.")
        )
      )
    )
    (princ "\nLineweight monitor: AggioCad.Lineweights.dll is not loaded, run Agl-Diagnostics.")
  )
  (princ)
)
